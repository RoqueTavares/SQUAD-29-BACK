using Microsoft.EntityFrameworkCore;
using RSIV.Application.Logs;
using RSIV.Application.PerfisAcesso;
using RSIV.Application.PerfisAcesso.DTOs;
using RSIV.Application.Usuarios;
using RSIV.Domain.Comum;
using RSIV.Domain.Enums;
using RSIV.Domain.Exceptions;
using RSIV.Domain.Seguranca;
using RSIV.Infrastructure.Data;

namespace RSIV.Infrastructure.Services;

public class PerfilAcessoService(AppDbContext db, ILogOperacaoService log) : IPerfilAcessoService
{
    private const string EntidadeLog = "PerfilAcesso";
    private static readonly string[] NomesReservados = ["Administrador", "Gestor", "Personalizado", "Aplicacao", "Cliente"];

    public IReadOnlyList<PermissaoResponse> ListarPermissoes() =>
        Permissoes.Catalogo.Where(p => Permissoes.Todas.Contains(p.Codigo)).Select(p => new PermissaoResponse(p.Codigo, p.Grupo, p.Descricao)).ToList();

    public async Task<IReadOnlyList<PerfilAcessoResponse>> ListarAsync()
    {
        var contagens = await db.Usuarios.AsNoTracking()
            .GroupBy(u => new { u.Perfil, u.PerfilAcessoId })
            .Select(g => new { g.Key.Perfil, g.Key.PerfilAcessoId, Total = g.Count() })
            .ToListAsync();

        var personalizados = await db.PerfisAcesso.AsNoTracking().OrderBy(p => p.Nome).ToListAsync();

        var resposta = new List<PerfilAcessoResponse>
        {
            new(null, nameof(PerfilUsuario.Administrador), "Acesso total ao sistema. Não pode ser alterado.", true,
                Permissoes.Efetivas(nameof(PerfilUsuario.Administrador), null),
                contagens.Where(c => c.Perfil == nameof(PerfilUsuario.Administrador)).Sum(c => c.Total), null),
            new(null, nameof(PerfilUsuario.Gestor), "Gerencia campanhas, aprovações e vouchers. Não pode ser alterado.", true,
                Permissoes.Efetivas(nameof(PerfilUsuario.Gestor), null),
                contagens.Where(c => c.Perfil == nameof(PerfilUsuario.Gestor)).Sum(c => c.Total), null),
            new(null, nameof(PerfilUsuario.Cliente), "Portal do cliente: consulta apenas os próprios vouchers. Não pode ser alterado.", true,
                Permissoes.Efetivas(nameof(PerfilUsuario.Cliente), null),
                contagens.Where(c => c.Perfil == nameof(PerfilUsuario.Cliente)).Sum(c => c.Total), null)
        };

        resposta.AddRange(personalizados.Select(p =>
            ToResponse(p, contagens.Where(c => c.PerfilAcessoId == p.Id).Sum(c => c.Total))));
        return resposta;
    }

    public async Task<PerfilAcessoResponse> CriarAsync(SalvarPerfilAcessoRequest request, AtorUsuario ator)
    {
        var nome = await NomeValidoAsync(request.Nome, idIgnorado: null);
        var permissoes = PermissoesValidas(request.Permissoes, ator);

        var agora = DateTime.UtcNow;
        var perfil = new PerfilAcesso
        {
            Id = Guid.NewGuid(),
            Nome = nome,
            Descricao = DescricaoLimpa(request.Descricao),
            Permissoes = permissoes,
            CreatedAt = agora,
            UpdatedAt = agora
        };

        db.PerfisAcesso.Add(perfil);
        await db.SaveChangesAsync();
        await log.RegistrarAsync(OperacaoLog.PerfilAcessoCriado, EntidadeLog, perfil.Id, ator.Id,
            $"{perfil.Nome}: {string.Join(", ", permissoes)}");
        return ToResponse(perfil, 0);
    }

    public async Task<PerfilAcessoResponse> AtualizarAsync(Guid id, SalvarPerfilAcessoRequest request, AtorUsuario ator)
    {
        var perfil = await BuscarAsync(id);
        if (!ator.PodeConceder(perfil.Permissoes))
            throw new AcessoNegadoException("PERFIL_ACIMA_DO_SEU_NIVEL",
                "Este perfil possui permissões que você não tem e não pode ser alterado por você.");

        perfil.Nome = await NomeValidoAsync(request.Nome, idIgnorado: id);
        perfil.Descricao = DescricaoLimpa(request.Descricao);
        perfil.Permissoes = PermissoesValidas(request.Permissoes, ator);
        perfil.UpdatedAt = DateTime.UtcNow;

        await db.SaveChangesAsync();
        await log.RegistrarAsync(OperacaoLog.PerfilAcessoAtualizado, EntidadeLog, perfil.Id, ator.Id,
            $"{perfil.Nome}: {string.Join(", ", perfil.Permissoes)}");

        var total = await db.Usuarios.CountAsync(u => u.PerfilAcessoId == id);
        return ToResponse(perfil, total);
    }

    public async Task ExcluirAsync(Guid id, AtorUsuario ator)
    {
        var perfil = await BuscarAsync(id);
        if (!ator.PodeConceder(perfil.Permissoes))
            throw new AcessoNegadoException("PERFIL_ACIMA_DO_SEU_NIVEL",
                "Este perfil possui permissões que você não tem e não pode ser excluído por você.");

        if (await db.Usuarios.AnyAsync(u => u.PerfilAcessoId == id))
            throw new ConflitoException("PERFIL_EM_USO",
                "Existem usuários com este perfil. Mude o perfil deles antes de excluir.");

        db.PerfisAcesso.Remove(perfil);
        await db.SaveChangesAsync();
        await log.RegistrarAsync(OperacaoLog.PerfilAcessoExcluido, EntidadeLog, id, ator.Id, perfil.Nome);
    }

    private async Task<PerfilAcesso> BuscarAsync(Guid id) =>
        await db.PerfisAcesso.FindAsync(id)
        ?? throw new NaoEncontradoException("PERFIL_ACESSO_NAO_ENCONTRADO", "Perfil de acesso não encontrado.");

    private async Task<string> NomeValidoAsync(string nome, Guid? idIgnorado)
    {
        var limpo = nome.Trim();
        if (limpo.Length == 0)
            throw new ValidacaoException("CAMPO_INVALIDO", "O nome é obrigatório.", "nome");
        if (NomesReservados.Contains(limpo, StringComparer.OrdinalIgnoreCase))
            throw new ConflitoException("NOME_RESERVADO", "Este nome é reservado para perfis do sistema.", "nome");

        var minusculo = limpo.ToLower();
        if (await db.PerfisAcesso.AnyAsync(p => p.Id != idIgnorado && p.Nome.ToLower() == minusculo))
            throw new ConflitoException("PERFIL_JA_CADASTRADO", "Já existe um perfil de acesso com este nome.", "nome");
        return limpo;
    }

    private static List<string> PermissoesValidas(IEnumerable<string>? informadas, AtorUsuario ator)
    {
        var lista = (informadas ?? []).Select(p => p.Trim()).Where(p => p.Length > 0).Distinct().Order().ToList();
        if (lista.Count == 0)
            throw new ValidacaoException("CAMPO_INVALIDO", "Selecione ao menos uma permissão.", "permissoes");

        // Todas exclui meus_vouchers.ver, exclusiva do perfil de sistema Cliente.
        var desconhecidas = lista.Where(p => !Permissoes.Todas.Contains(p)).ToList();
        if (desconhecidas.Count > 0)
            throw new ValidacaoException("PERMISSAO_INVALIDA",
                $"Permissões desconhecidas: {string.Join(", ", desconhecidas)}.", "permissoes");

        if (!ator.PodeConceder(lista))
            throw new AcessoNegadoException("ELEVACAO_DE_PRIVILEGIO",
                "Você não pode conceder permissões que você mesmo não possui.");
        return lista;
    }

    private static string? DescricaoLimpa(string? descricao) =>
        string.IsNullOrWhiteSpace(descricao) ? null : descricao.Trim();

    private static PerfilAcessoResponse ToResponse(PerfilAcesso p, int totalUsuarios) =>
        new(p.Id, p.Nome, p.Descricao, false, p.Permissoes.Order().ToList(), totalUsuarios, p.UpdatedAt);
}
