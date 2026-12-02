using Microsoft.EntityFrameworkCore;
using RSIV.Application.Campanhas.DTOs;
using RSIV.Application.Logs;
using RSIV.Application.Usuarios;
using RSIV.Application.Usuarios.DTOs;
using RSIV.Domain.Comum;
using RSIV.Domain.Enums;
using RSIV.Domain.Exceptions;
using RSIV.Domain.Seguranca;
using RSIV.Infrastructure.Data;

namespace RSIV.Infrastructure.Services;

public class UsuarioService(AppDbContext db, ILogOperacaoService log) : IUsuarioService
{
    private const int TamanhoMaximoPagina = 100;
    private const string EntidadeLog = "Usuario";

    public async Task<UsuarioResponse> CriarAsync(CriarUsuarioRequest request, AtorUsuario ator)
    {
        var email = EmailNormalizador.Normalizar(request.Email);
        await GarantirEmailDisponivelAsync(email, idIgnorado: null);

        ValidarTamanhoSenha(request.Senha);
        var perfil = request.Perfil
            ?? throw new ValidacaoException("CAMPO_INVALIDO", "O perfil é obrigatório (Administrador, Gestor ou Personalizado).", "perfil");
        var perfilAcesso = await ResolverAcessoAsync(perfil, request.PerfilAcessoId, ator);
        await GarantirGrupoAsync(request.GrupoId);
        var clienteId = await ResolverClienteAsync(perfil, request.ClienteId, request.GrupoId);

        var agora = DateTime.UtcNow;
        var usuario = new Usuario
        {
            Id = Guid.NewGuid(),
            Nome = NomeValido(request.Nome),
            Email = email,
            SenhaHash = BCrypt.Net.BCrypt.HashPassword(request.Senha),
            Perfil = perfil.ToString(),
            PerfilAcessoId = perfilAcesso?.Id,
            PerfilAcesso = perfilAcesso,
            GrupoId = request.GrupoId,
            ClienteId = clienteId,
            CreatedAt = agora,
            UpdatedAt = agora
        };

        db.Usuarios.Add(usuario);
        await db.SaveChangesAsync();
        await log.RegistrarAsync(OperacaoLog.UsuarioCriado, EntidadeLog, usuario.Id, ator.Id,
            $"Perfil: {DescricaoPerfil(usuario)}");
        return ToResponse(usuario);
    }

    public async Task<PagedResult<UsuarioResponse>> ListarAsync(
        int page, int pageSize, PerfilUsuario? perfil, string? busca = null, bool? ativo = null)
    {
        page = Math.Max(page, 1);
        pageSize = Math.Clamp(pageSize, 1, TamanhoMaximoPagina);

        var query = db.Usuarios.AsNoTracking().Include(u => u.PerfilAcesso).AsQueryable();
        var perfilTexto = perfil?.ToString();
        if (perfilTexto is not null)
            query = query.Where(u => u.Perfil == perfilTexto);
        if (ativo is not null)
            query = query.Where(u => u.Ativo == ativo);
        if (!string.IsNullOrWhiteSpace(busca))
        {
            var termo = busca.Trim().ToLower();
            query = query.Where(u => u.Nome.ToLower().Contains(termo) || u.Email.Contains(termo));
        }

        var total = await query.CountAsync();
        var usuarios = await query
            .OrderBy(u => u.Nome)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        return new PagedResult<UsuarioResponse>(usuarios.Select(ToResponse).ToList(), total, page, pageSize);
    }

    public async Task<UsuarioResponse> ObterPorIdAsync(Guid id) => ToResponse(await BuscarAsync(id));

    public async Task<UsuarioResponse> AtualizarAsync(Guid id, AtualizarUsuarioRequest request, AtorUsuario ator)
    {
        var usuario = await BuscarAsync(id);
        var proprio = usuario.Id == ator.Id;
        if (!proprio) GarantirNivel(usuario, ator);

        // O perfil Cliente é definido na criação (vínculo com o cadastro do cliente) e não troca depois.
        var ehCliente = usuario.Perfil == nameof(PerfilUsuario.Cliente);
        if (ehCliente && ((request.Perfil is not null && request.Perfil != PerfilUsuario.Cliente)
                          || request.PerfilAcessoId is not null || request.GrupoId is not null))
            throw new ValidacaoException("PERFIL_CLIENTE_IMUTAVEL",
                "O perfil, o perfil de acesso e o grupo de um usuário Cliente não podem ser alterados.", "perfil");
        if (!ehCliente && request.Perfil == PerfilUsuario.Cliente)
            throw new ValidacaoException("PERFIL_CLIENTE_SOMENTE_NA_CRIACAO",
                "O perfil Cliente só pode ser definido ao criar o usuário, vinculando-o a um cliente.", "perfil");

        var mudaAcesso = (request.Perfil is not null && request.Perfil.Value.ToString() != usuario.Perfil)
            || (request.PerfilAcessoId is not null && request.PerfilAcessoId != usuario.PerfilAcessoId)
            || (request.GrupoId is not null && request.GrupoId != usuario.GrupoId)
            || request.Ativo is false;
        if (proprio && mudaAcesso)
            throw new AcessoNegadoException("AUTOALTERACAO_DE_ACESSO",
                "Você não pode alterar o próprio perfil, grupo ou situação. Peça a outro administrador.");

        var desativando = request.Ativo is false && usuario.Ativo;
        var novoPerfil = request.Perfil ?? Enum.Parse<PerfilUsuario>(usuario.Perfil);
        var perfilMudou = !ehCliente && (request.Perfil is not null || request.PerfilAcessoId is not null);

        var novoPerfilAcesso = usuario.PerfilAcesso;
        if (perfilMudou)
        {
            var acessoId = request.PerfilAcessoId ?? (novoPerfil == PerfilUsuario.Personalizado ? usuario.PerfilAcessoId : null);
            novoPerfilAcesso = await ResolverAcessoAsync(novoPerfil, acessoId, ator);
        }

        var deixaDeSerAdmin = usuario.Perfil == nameof(PerfilUsuario.Administrador)
            && (novoPerfil != PerfilUsuario.Administrador || desativando);
        if (usuario.Ativo && deixaDeSerAdmin)
            await GarantirOutroAdministradorAsync(usuario.Id);

        if (request.Nome is not null)
            usuario.Nome = NomeValido(request.Nome);

        if (request.Email is not null)
        {
            var email = EmailNormalizador.Normalizar(request.Email);
            await GarantirEmailDisponivelAsync(email, idIgnorado: id);
            usuario.Email = email;
        }

        if (request.Senha is not null)
        {
            ValidarTamanhoSenha(request.Senha);
            usuario.SenhaHash = BCrypt.Net.BCrypt.HashPassword(request.Senha);
            await RevogarSessoesAsync(id);
        }

        if (perfilMudou)
        {
            usuario.Perfil = novoPerfil.ToString();
            usuario.PerfilAcesso = novoPerfilAcesso;
            usuario.PerfilAcessoId = novoPerfilAcesso?.Id;
        }

        if (request.GrupoId is not null)
        {
            await GarantirGrupoAsync(request.GrupoId);
            usuario.GrupoId = request.GrupoId;
        }

        if (request.Ativo is not null) usuario.Ativo = request.Ativo.Value;
        if (request.Ativo is false) await RevogarSessoesAsync(id);
        usuario.UpdatedAt = DateTime.UtcNow;

        await db.SaveChangesAsync();
        await log.RegistrarAsync(desativando ? OperacaoLog.UsuarioDesativado : OperacaoLog.UsuarioAtualizado,
            EntidadeLog, usuario.Id, ator.Id, $"Perfil: {DescricaoPerfil(usuario)}");
        return ToResponse(usuario);
    }

    public async Task RedefinirSenhaAsync(Guid id, RedefinirSenhaRequest request, AtorUsuario ator)
    {
        var usuario = await BuscarAsync(id);
        if (usuario.Id != ator.Id) GarantirNivel(usuario, ator);

        ValidarTamanhoSenha(request.NovaSenha);
        usuario.SenhaHash = BCrypt.Net.BCrypt.HashPassword(request.NovaSenha);
        usuario.UpdatedAt = DateTime.UtcNow;
        await RevogarSessoesAsync(id);
        await db.SaveChangesAsync();
        await log.RegistrarAsync(OperacaoLog.UsuarioSenhaRedefinida, EntidadeLog, usuario.Id, ator.Id);
    }

    public async Task ExcluirAsync(Guid id, AtorUsuario ator)
    {
        var usuario = await BuscarAsync(id);

        if (usuario.Id == ator.Id)
            throw new ConflitoException("EXCLUSAO_PROPRIO_USUARIO", "Você não pode excluir o seu próprio usuário.");

        GarantirNivel(usuario, ator);
        if (usuario.Ativo && usuario.Perfil == nameof(PerfilUsuario.Administrador))
            await GarantirOutroAdministradorAsync(usuario.Id);

        db.Usuarios.Remove(usuario);
        await db.SaveChangesAsync();
        await log.RegistrarAsync(OperacaoLog.UsuarioExcluido, EntidadeLog, id, ator.Id, $"E-mail: {usuario.Email}");
    }

    // Valida o perfil pedido e impede conceder acesso que o próprio ator não possui.
    private async Task<PerfilAcesso?> ResolverAcessoAsync(PerfilUsuario perfil, Guid? perfilAcessoId, AtorUsuario ator)
    {
        if (perfil == PerfilUsuario.Cliente)
        {
            // Perfil de menor privilégio (só os próprios vouchers): qualquer um com usuarios.gerenciar pode conceder.
            if (perfilAcessoId is not null)
                throw new ValidacaoException("CAMPO_INVALIDO",
                    "O perfil de acesso só pode ser informado para o perfil Personalizado.", "perfilAcessoId");
            return null;
        }

        if (perfil != PerfilUsuario.Personalizado)
        {
            if (perfilAcessoId is not null)
                throw new ValidacaoException("CAMPO_INVALIDO",
                    "O perfil de acesso só pode ser informado para o perfil Personalizado.", "perfilAcessoId");

            var padrao = Permissoes.Efetivas(perfil.ToString(), null);
            if (perfil == PerfilUsuario.Administrador ? !ator.EhAdministrador : !ator.PodeConceder(padrao))
                throw new AcessoNegadoException("ELEVACAO_DE_PRIVILEGIO",
                    $"Você não pode conceder o perfil {perfil}: ele possui permissões que você não tem.");
            return null;
        }

        if (perfilAcessoId is null)
            throw new ValidacaoException("CAMPO_INVALIDO", "Informe o perfil de acesso do usuário.", "perfilAcessoId");

        var perfilAcesso = await db.PerfisAcesso.FirstOrDefaultAsync(p => p.Id == perfilAcessoId)
            ?? throw new NaoEncontradoException("PERFIL_ACESSO_NAO_ENCONTRADO", "Perfil de acesso não encontrado.");

        if (!ator.PodeConceder(perfilAcesso.Permissoes))
            throw new AcessoNegadoException("ELEVACAO_DE_PRIVILEGIO",
                "Este perfil possui permissões que você não tem e não pode ser concedido por você.");

        return perfilAcesso;
    }

    // Quem não tem todas as permissões do alvo (ex.: não-admin editando um administrador) não pode alterá-lo.
    private static void GarantirNivel(Usuario alvo, AtorUsuario ator)
    {
        if (alvo.Perfil == nameof(PerfilUsuario.Cliente)) return;
        if (!ator.PodeConceder(alvo.PermissoesEfetivas()))
            throw new AcessoNegadoException("USUARIO_ACIMA_DO_SEU_NIVEL",
                "Este usuário possui acessos acima do seu nível e não pode ser alterado por você.");
    }

    private async Task GarantirOutroAdministradorAsync(Guid idIgnorado)
    {
        var existeOutro = await db.Usuarios.AnyAsync(u =>
            u.Id != idIgnorado && u.Ativo && u.Perfil == nameof(PerfilUsuario.Administrador));
        if (!existeOutro)
            throw new ConflitoException("ULTIMO_ADMINISTRADOR",
                "Deve existir ao menos um administrador ativo. Cadastre outro antes de remover este.");
    }

    // O perfil Cliente exige um cliente existente e ainda sem login; os demais perfis não aceitam cliente.
    private async Task<Guid?> ResolverClienteAsync(PerfilUsuario perfil, Guid? clienteId, Guid? grupoId)
    {
        if (perfil != PerfilUsuario.Cliente)
        {
            if (clienteId is not null)
                throw new ValidacaoException("CAMPO_INVALIDO",
                    "O cliente só pode ser informado para o perfil Cliente.", "clienteId");
            return null;
        }

        if (grupoId is not null)
            throw new ValidacaoException("CAMPO_INVALIDO", "Usuários Cliente não pertencem a grupos de lojas.", "grupoId");
        if (clienteId is null)
            throw new ValidacaoException("CAMPO_INVALIDO", "Informe o cliente vinculado ao usuário.", "clienteId");
        if (!await db.Clientes.AnyAsync(c => c.Id == clienteId))
            throw new NaoEncontradoException("CLIENTE_NAO_ENCONTRADO", "Cliente não encontrado.");
        if (await db.Usuarios.AnyAsync(u => u.ClienteId == clienteId))
            throw new ConflitoException("CLIENTE_JA_POSSUI_USUARIO", "Este cliente já possui um usuário de acesso.", "clienteId");

        return clienteId;
    }

    private async Task GarantirGrupoAsync(Guid? grupoId)
    {
        if (grupoId is not null && !await db.GruposLojas.AnyAsync(g => g.Id == grupoId))
            throw new ValidacaoException("CAMPO_INVALIDO", "Grupo de lojas não encontrado.", "grupoId");
    }

    private async Task RevogarSessoesAsync(Guid usuarioId)
    {
        var agora = DateTime.UtcNow;
        var ativos = await db.RefreshTokens
            .Where(t => t.UsuarioId == usuarioId && t.RevogadoEm == null)
            .ToListAsync();

        foreach (var token in ativos)
            token.RevogadoEm = agora;
    }

    private async Task<Usuario> BuscarAsync(Guid id) =>
        await db.Usuarios.Include(u => u.PerfilAcesso).FirstOrDefaultAsync(u => u.Id == id)
        ?? throw new NaoEncontradoException("USUARIO_NAO_ENCONTRADO", "Usuário não encontrado.");

    private async Task GarantirEmailDisponivelAsync(string email, Guid? idIgnorado)
    {
        var emUso = await db.Usuarios.AnyAsync(u => u.Email == email && u.Id != idIgnorado);
        if (emUso)
            throw new ConflitoException("EMAIL_JA_CADASTRADO", "Já existe um usuário com este e-mail.", "email");
    }

    private static string NomeValido(string nome)
    {
        var limpo = nome.Trim();
        if (limpo.Length == 0)
            throw new ValidacaoException("CAMPO_INVALIDO", "O nome é obrigatório.", "nome");
        return limpo;
    }

    private static string DescricaoPerfil(Usuario u) => u.PerfilAcesso?.Nome ?? u.Perfil;

    private static UsuarioResponse ToResponse(Usuario u) =>
        new(u.Id, u.Nome, u.Email, Enum.Parse<PerfilUsuario>(u.Perfil), u.GrupoId, u.CreatedAt,
            u.UpdatedAt ?? u.CreatedAt, u.Ativo, u.PerfilAcessoId, u.PerfilAcesso?.Nome, u.PermissoesEfetivas(), u.ClienteId);

    // O BCrypt considera só os 72 primeiros bytes da senha: o excedente seria ignorado em silêncio.
    private static void ValidarTamanhoSenha(string? senha)
    {
        if (senha is not null && System.Text.Encoding.UTF8.GetByteCount(senha) > 72)
            throw new ValidacaoException("SENHA_INVALIDA", "A senha deve ter no máximo 72 bytes (caracteres acentuados ocupam mais de um byte).", "senha");
    }
}
