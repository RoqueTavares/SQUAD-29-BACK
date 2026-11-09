using Microsoft.EntityFrameworkCore;
using RSIV.Application.Usuarios;
using RSIV.Application.Usuarios.DTOs;
using RSIV.Domain.Seguranca;
using RSIV.Domain.Comum;
using RSIV.Domain.Enums;
using RSIV.Domain.Exceptions;
using RSIV.Infrastructure.Data;
using RSIV.Infrastructure.Services;

namespace RSIV.Tests.Usuarios;

public class UsuarioServiceTests
{
    private readonly AppDbContext _db = new(new DbContextOptionsBuilder<AppDbContext>()
        .UseInMemoryDatabase($"usuarios-{Guid.NewGuid()}")
        .Options);

    private static readonly AtorUsuario Admin = new(Guid.NewGuid(), true, Permissoes.Todas);

    private UsuarioService Service => new(_db, new LogOperacaoService(_db));

    private static CriarUsuarioRequest NovoUsuario(string email = "ana@rsiv.com", PerfilUsuario perfil = PerfilUsuario.Gestor) =>
        new("Ana Souza", email, "senha-segura-123", perfil, null);

    [Fact]
    public async Task Criar_grava_a_senha_como_hash_bcrypt()
    {
        var criado = await Service.CriarAsync(NovoUsuario(), Admin);

        var usuario = await _db.Usuarios.SingleAsync(u => u.Id == criado.Id);
        Assert.NotEqual("senha-segura-123", usuario.SenhaHash);
        Assert.True(BCrypt.Net.BCrypt.Verify("senha-segura-123", usuario.SenhaHash));
    }

    [Fact]
    public async Task Criar_normaliza_o_email_para_minusculas_sem_espacos()
    {
        var criado = await Service.CriarAsync(NovoUsuario(email: "  Ana.Souza@RSIV.com "), Admin);

        Assert.Equal("ana.souza@rsiv.com", criado.Email);
    }

    [Fact]
    public async Task Criar_preenche_datas_de_criacao_e_atualizacao()
    {
        var antes = DateTime.UtcNow;

        var criado = await Service.CriarAsync(NovoUsuario(), Admin);

        Assert.InRange(criado.CreatedAt, antes, DateTime.UtcNow);
        Assert.Equal(criado.CreatedAt, criado.UpdatedAt);
    }

    [Fact]
    public async Task Criar_com_email_ja_cadastrado_lanca_conflito_mesmo_com_caixa_diferente()
    {
        await Service.CriarAsync(NovoUsuario(email: "ana@rsiv.com"), Admin);

        var erro = await Assert.ThrowsAsync<ConflitoException>(() =>
            Service.CriarAsync(NovoUsuario(email: "ANA@rsiv.com"), Admin));

        var detalhe = Assert.Single(erro.Erros);
        Assert.Equal("EMAIL_JA_CADASTRADO", detalhe.Codigo);
        Assert.Equal("email", detalhe.Campo);
    }

    [Fact]
    public async Task Obter_usuario_inexistente_lanca_nao_encontrado()
    {
        var erro = await Assert.ThrowsAsync<NaoEncontradoException>(() => Service.ObterPorIdAsync(Guid.NewGuid()));

        Assert.Equal("USUARIO_NAO_ENCONTRADO", Assert.Single(erro.Erros).Codigo);
    }

    [Fact]
    public async Task Listar_filtra_por_perfil()
    {
        await Service.CriarAsync(NovoUsuario(email: "admin@rsiv.com", perfil: PerfilUsuario.Administrador), Admin);
        await Service.CriarAsync(NovoUsuario(email: "gestor1@rsiv.com", perfil: PerfilUsuario.Gestor), Admin);
        await Service.CriarAsync(NovoUsuario(email: "gestor2@rsiv.com", perfil: PerfilUsuario.Gestor), Admin);

        var resultado = await Service.ListarAsync(page: 1, pageSize: 10, PerfilUsuario.Gestor);

        Assert.Equal(2, resultado.Total);
        Assert.All(resultado.Items, u => Assert.Equal(PerfilUsuario.Gestor, u.Perfil));
    }

    [Fact]
    public async Task Atualizar_altera_somente_os_campos_enviados()
    {
        var criado = await Service.CriarAsync(NovoUsuario(), Admin);

        var atualizado = await Service.AtualizarAsync(criado.Id,
            new AtualizarUsuarioRequest(Nome: "Ana Lima", Email: null, Senha: null, Perfil: null, GrupoId: null), Admin);

        Assert.Equal("Ana Lima", atualizado.Nome);
        Assert.Equal(criado.Email, atualizado.Email);
        Assert.Equal(criado.Perfil, atualizado.Perfil);
    }

    [Fact]
    public async Task Atualizar_senha_grava_novo_hash()
    {
        var criado = await Service.CriarAsync(NovoUsuario(), Admin);

        await Service.AtualizarAsync(criado.Id,
            new AtualizarUsuarioRequest(null, null, Senha: "nova-senha-456", null, null), Admin);

        var usuario = await _db.Usuarios.SingleAsync(u => u.Id == criado.Id);
        Assert.True(BCrypt.Net.BCrypt.Verify("nova-senha-456", usuario.SenhaHash));
    }

    [Fact]
    public async Task Atualizar_para_email_de_outro_usuario_lanca_conflito()
    {
        await Service.CriarAsync(NovoUsuario(email: "ana@rsiv.com"), Admin);
        var bruno = await Service.CriarAsync(NovoUsuario(email: "bruno@rsiv.com"), Admin);

        var erro = await Assert.ThrowsAsync<ConflitoException>(() => Service.AtualizarAsync(bruno.Id,
            new AtualizarUsuarioRequest(null, Email: "Ana@rsiv.com", null, null, null), Admin));

        Assert.Equal("EMAIL_JA_CADASTRADO", Assert.Single(erro.Erros).Codigo);
    }

    [Fact]
    public async Task Atualizar_mantendo_o_proprio_email_nao_gera_conflito()
    {
        var criado = await Service.CriarAsync(NovoUsuario(email: "ana@rsiv.com"), Admin);

        var atualizado = await Service.AtualizarAsync(criado.Id,
            new AtualizarUsuarioRequest(null, Email: "ANA@rsiv.com", null, null, null), Admin);

        Assert.Equal("ana@rsiv.com", atualizado.Email);
    }

    [Fact]
    public async Task Atualizar_com_nome_em_branco_lanca_validacao()
    {
        var criado = await Service.CriarAsync(NovoUsuario(), Admin);

        var erro = await Assert.ThrowsAsync<ValidacaoException>(() => Service.AtualizarAsync(criado.Id,
            new AtualizarUsuarioRequest(Nome: "   ", null, null, null, null), Admin));

        Assert.Equal("nome", Assert.Single(erro.Erros).Campo);
    }

    [Fact]
    public async Task Atualizar_usuario_inexistente_lanca_nao_encontrado()
    {
        await Assert.ThrowsAsync<NaoEncontradoException>(() => Service.AtualizarAsync(Guid.NewGuid(),
            new AtualizarUsuarioRequest("Nome", null, null, null, null), Admin));
    }

    [Fact]
    public async Task Excluir_remove_o_usuario()
    {
        var criado = await Service.CriarAsync(NovoUsuario(), Admin);

        await Service.ExcluirAsync(criado.Id, Admin);

        Assert.False(await _db.Usuarios.AnyAsync(u => u.Id == criado.Id));
    }

    [Fact]
    public async Task Excluir_o_proprio_usuario_logado_lanca_conflito()
    {
        var criado = await Service.CriarAsync(NovoUsuario(perfil: PerfilUsuario.Administrador), Admin);

        var erro = await Assert.ThrowsAsync<ConflitoException>(() =>
            Service.ExcluirAsync(criado.Id, new AtorUsuario(criado.Id, true, Permissoes.Todas)));

        Assert.Equal("EXCLUSAO_PROPRIO_USUARIO", Assert.Single(erro.Erros).Codigo);
        Assert.True(await _db.Usuarios.AnyAsync(u => u.Id == criado.Id));
    }

    [Fact]
    public async Task Excluir_usuario_inexistente_lanca_nao_encontrado()
    {
        await Assert.ThrowsAsync<NaoEncontradoException>(() =>
            Service.ExcluirAsync(Guid.NewGuid(), Admin));
    }
}
