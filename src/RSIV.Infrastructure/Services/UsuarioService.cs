using Microsoft.EntityFrameworkCore;
using RSIV.Application.Campanhas.DTOs;
using RSIV.Application.Usuarios;
using RSIV.Application.Usuarios.DTOs;
using RSIV.Domain.Entities;
using RSIV.Domain.Enums;
using RSIV.Domain.Exceptions;
using RSIV.Infrastructure.Data;

namespace RSIV.Infrastructure.Services;

public class UsuarioService(AppDbContext db) : IUsuarioService
{
    private const int TamanhoMaximoPagina = 100;

    public async Task<UsuarioResponse> CriarAsync(CriarUsuarioRequest request)
    {
        var email = Usuario.NormalizarEmail(request.Email);
        await GarantirEmailDisponivelAsync(email, idIgnorado: null);

        var agora = DateTime.UtcNow;
        var usuario = new Usuario
        {
            id = Guid.NewGuid(),
            nome = NomeValido(request.Nome),
            email = email,
            senha_hash = BCrypt.Net.BCrypt.HashPassword(request.Senha),
            perfil = request.Perfil
                ?? throw new ValidacaoException("CAMPO_INVALIDO", "O perfil é obrigatório (Administrador ou Gestor).", "perfil"),
            grupo_id = request.GrupoId,
            created_at = agora,
            updated_at = agora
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
        if (perfil is not null)
            query = query.Where(u => u.perfil == perfil);

        var total = await query.CountAsync();
        var usuarios = await query
            .OrderBy(u => u.nome)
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
            usuario.nome = NomeValido(request.Nome);

        if (request.Email is not null)
        {
            var email = Usuario.NormalizarEmail(request.Email);
            await GarantirEmailDisponivelAsync(email, idIgnorado: id);
            usuario.email = email;
        }

        if (request.Senha is not null)
            usuario.senha_hash = BCrypt.Net.BCrypt.HashPassword(request.Senha);

        if (request.Perfil is not null) usuario.perfil = request.Perfil.Value;
        if (request.GrupoId is not null) usuario.grupo_id = request.GrupoId;
        usuario.updated_at = DateTime.UtcNow;

        await db.SaveChangesAsync();
        return ToResponse(usuario);
    }

    public async Task ExcluirAsync(Guid id, Guid usuarioLogadoId)
    {
        var usuario = await BuscarAsync(id);

        if (usuario.id == usuarioLogadoId)
            throw new ConflitoException("EXCLUSAO_PROPRIO_USUARIO", "Você não pode excluir o seu próprio usuário.");

        db.Usuarios.Remove(usuario);
        await db.SaveChangesAsync();
    }

    private async Task<Usuario> BuscarAsync(Guid id) =>
        await db.Usuarios.FindAsync(id)
        ?? throw new NaoEncontradoException("USUARIO_NAO_ENCONTRADO", "Usuário não encontrado.");

    private async Task GarantirEmailDisponivelAsync(string email, Guid? idIgnorado)
    {
        var emUso = await db.Usuarios.AnyAsync(u => u.email == email && u.id != idIgnorado);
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
        new(u.id, u.nome, u.email, u.perfil, u.grupo_id, u.created_at, u.updated_at);
}
