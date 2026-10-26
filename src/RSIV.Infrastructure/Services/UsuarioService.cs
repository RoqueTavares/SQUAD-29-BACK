using Microsoft.EntityFrameworkCore;
using RSIV.Application.Campanhas.DTOs;
using RSIV.Application.Usuarios;
using RSIV.Application.Usuarios.DTOs;
using RSIV.Domain.Comum;
using RSIV.Domain.Enums;
using RSIV.Domain.Exceptions;
using RSIV.Infrastructure.Data;

namespace RSIV.Infrastructure.Services;

public class UsuarioService(AppDbContext db) : IUsuarioService
{
    private const int TamanhoMaximoPagina = 100;

    public async Task<UsuarioResponse> CriarAsync(CriarUsuarioRequest request)
    {
        var email = EmailNormalizador.Normalizar(request.Email);
        await GarantirEmailDisponivelAsync(email, idIgnorado: null);

        var agora = DateTime.UtcNow;
        var usuario = new Usuario
        {
            Id = Guid.NewGuid(),
            Nome = NomeValido(request.Nome),
            Email = email,
            SenhaHash = BCrypt.Net.BCrypt.HashPassword(request.Senha),
            Perfil = (request.Perfil
                ?? throw new ValidacaoException("CAMPO_INVALIDO", "O perfil é obrigatório (Administrador ou Gestor).", "perfil")).ToString(),
            GrupoId = request.GrupoId,
            CreatedAt = agora,
            UpdatedAt = agora
        };

        db.Usuarios.Add(usuario);
        await db.SaveChangesAsync();
        return ToResponse(usuario);
    }

    public async Task<PagedResult<UsuarioResponse>> ListarAsync(int page, int pageSize, PerfilUsuario? perfil)
    {
        page = Math.Max(page, 1);
        pageSize = Math.Clamp(pageSize, 1, TamanhoMaximoPagina);

        var query = db.Usuarios.AsQueryable();
        var perfilTexto = perfil?.ToString();
        if (perfilTexto is not null)
            query = query.Where(u => u.Perfil == perfilTexto);

        var total = await query.CountAsync();
        var usuarios = await query
            .OrderBy(u => u.Nome)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        return new PagedResult<UsuarioResponse>(usuarios.Select(ToResponse).ToList(), total, page, pageSize);
    }

    public async Task<UsuarioResponse> ObterPorIdAsync(Guid id) => ToResponse(await BuscarAsync(id));

    public async Task<UsuarioResponse> AtualizarAsync(Guid id, AtualizarUsuarioRequest request)
    {
        var usuario = await BuscarAsync(id);

        if (request.Nome is not null)
            usuario.Nome = NomeValido(request.Nome);

        if (request.Email is not null)
        {
            var email = EmailNormalizador.Normalizar(request.Email);
            await GarantirEmailDisponivelAsync(email, idIgnorado: id);
            usuario.Email = email;
        }

        if (request.Senha is not null)
            usuario.SenhaHash = BCrypt.Net.BCrypt.HashPassword(request.Senha);

        if (request.Perfil is not null) usuario.Perfil = request.Perfil.Value.ToString();
        if (request.GrupoId is not null) usuario.GrupoId = request.GrupoId;

        if (request.Ativo is not null) usuario.Ativo = request.Ativo.Value;
        if (request.Ativo is false) await RevogarSessoesAsync(id);
        usuario.UpdatedAt = DateTime.UtcNow;

        await db.SaveChangesAsync();
        return ToResponse(usuario);
    }

    public async Task ExcluirAsync(Guid id, Guid usuarioLogadoId)
    {
        var usuario = await BuscarAsync(id);

        if (usuario.Id == usuarioLogadoId)
            throw new ConflitoException("EXCLUSAO_PROPRIO_USUARIO", "Você não pode excluir o seu próprio usuário.");

        db.Usuarios.Remove(usuario);
        await db.SaveChangesAsync();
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
        await db.Usuarios.FindAsync(id)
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

    private static UsuarioResponse ToResponse(Usuario u) =>
        new(u.Id, u.Nome, u.Email, Enum.Parse<PerfilUsuario>(u.Perfil), u.GrupoId, u.CreatedAt, u.UpdatedAt ?? u.CreatedAt);
}
