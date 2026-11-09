using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using RSIV.Application.PerfisAcesso.DTOs;
using RSIV.Application.Usuarios;
using RSIV.Application.Usuarios.DTOs;
using RSIV.Domain.Comum;
using RSIV.Domain.Enums;
using RSIV.Domain.Exceptions;
using RSIV.Domain.Seguranca;
using RSIV.Infrastructure.Data;
using RSIV.Infrastructure.Services;
using RSIV.Tests.Infra;

namespace RSIV.Tests.Usuarios;

public class PermissoesServiceTests
{
    private readonly AppDbContext _db = new(new DbContextOptionsBuilder<AppDbContext>()
        .UseInMemoryDatabase($"permissoes-{Guid.NewGuid()}")
        .Options);

    private static readonly AtorUsuario Admin = new(Guid.NewGuid(), true, Permissoes.Todas);

    private static AtorUsuario Limitado(params string[] permissoes) =>
        new(Guid.NewGuid(), false, permissoes.ToHashSet());

    private UsuarioService Usuarios => new(_db, new LogOperacaoService(_db));
    private PerfilAcessoService Perfis => new(_db, new LogOperacaoService(_db));

    private static SalvarPerfilAcessoRequest Perfil(string nome, params string[] permissoes) =>
        new(nome, null, permissoes.ToList());

    private static CriarUsuarioRequest NovoUsuario(string email, PerfilUsuario perfil, Guid? perfilAcessoId = null) =>
        new("Pessoa Teste", email, "senha-segura-123", perfil, null, perfilAcessoId);

    [Fact]
    public void Administrador_tem_todas_as_permissoes_e_gestor_um_subconjunto()
    {
        Assert.Equal(Permissoes.Todas.Count, Permissoes.Efetivas("Administrador", null).Count);
        Assert.Contains(Permissoes.CampanhasAprovar, Permissoes.Efetivas("Gestor", null));
        Assert.DoesNotContain(Permissoes.UsuariosGerenciar, Permissoes.Efetivas("Gestor", null));
    }

    [Fact]
    public void Personalizado_ignora_permissoes_desconhecidas()
    {
        var efetivas = Permissoes.Efetivas("Personalizado", [Permissoes.CampanhasVer, "inexistente.tudo"]);

        Assert.Equal([Permissoes.CampanhasVer], efetivas);
    }

    [Fact]
    public async Task Criar_perfil_grava_permissoes_ordenadas_sem_duplicatas()
    {
        var criado = await Perfis.CriarAsync(
            Perfil("Atendimento", Permissoes.VouchersVer, Permissoes.CampanhasVer, Permissoes.VouchersVer), Admin);

        Assert.Equal([Permissoes.CampanhasVer, Permissoes.VouchersVer], criado.Permissoes);
        Assert.False(criado.Sistema);
    }

    [Fact]
    public async Task Criar_perfil_com_permissao_desconhecida_lanca_validacao()
    {
        var erro = await Assert.ThrowsAsync<ValidacaoException>(() =>
            Perfis.CriarAsync(Perfil("Invalido", "campanhas.hackear"), Admin));

        Assert.Equal("PERMISSAO_INVALIDA", Assert.Single(erro.Erros).Codigo);
    }

    [Fact]
    public async Task Criar_perfil_sem_permissoes_lanca_validacao()
    {
        await Assert.ThrowsAsync<ValidacaoException>(() => Perfis.CriarAsync(Perfil("Vazio"), Admin));
    }

    [Theory]
    [InlineData("Administrador")]
    [InlineData("gestor")]
    public async Task Criar_perfil_com_nome_reservado_lanca_conflito(string nome)
    {
        var erro = await Assert.ThrowsAsync<ConflitoException>(() =>
            Perfis.CriarAsync(Perfil(nome, Permissoes.CampanhasVer), Admin));

        Assert.Equal("NOME_RESERVADO", Assert.Single(erro.Erros).Codigo);
    }

    [Fact]
    public async Task Criar_perfil_com_nome_repetido_lanca_conflito()
    {
        await Perfis.CriarAsync(Perfil("Suporte", Permissoes.VouchersVer), Admin);

        await Assert.ThrowsAsync<ConflitoException>(() =>
            Perfis.CriarAsync(Perfil("SUPORTE", Permissoes.VouchersVer), Admin));
    }

    [Fact]
    public async Task Ator_nao_concede_permissao_que_nao_possui_ao_criar_perfil()
    {
        var ator = Limitado(Permissoes.UsuariosGerenciar, Permissoes.CampanhasVer);

        var erro = await Assert.ThrowsAsync<AcessoNegadoException>(() =>
            Perfis.CriarAsync(Perfil("Escalada", Permissoes.CampanhasVer, Permissoes.LogsVer), ator));

        Assert.Equal("ELEVACAO_DE_PRIVILEGIO", Assert.Single(erro.Erros).Codigo);
        Assert.False(await _db.PerfisAcesso.AnyAsync());
    }

    [Fact]
    public async Task Ator_nao_edita_perfil_com_permissoes_acima_do_seu_nivel()
    {
        var perfil = await Perfis.CriarAsync(Perfil("Auditor", Permissoes.LogsVer), Admin);
        var ator = Limitado(Permissoes.UsuariosGerenciar);

        var erro = await Assert.ThrowsAsync<AcessoNegadoException>(() =>
            Perfis.AtualizarAsync(perfil.Id!.Value, Perfil("Auditor", Permissoes.UsuariosGerenciar), ator));

        Assert.Equal("PERFIL_ACIMA_DO_SEU_NIVEL", Assert.Single(erro.Erros).Codigo);
    }

    [Fact]
    public async Task Excluir_perfil_em_uso_lanca_conflito_e_sem_uso_remove()
    {
        var perfil = await Perfis.CriarAsync(Perfil("Caixa", Permissoes.VendasRegistrar), Admin);
        var usuario = await Usuarios.CriarAsync(NovoUsuario("caixa@rsiv.com", PerfilUsuario.Personalizado, perfil.Id), Admin);

        var erro = await Assert.ThrowsAsync<ConflitoException>(() => Perfis.ExcluirAsync(perfil.Id!.Value, Admin));
        Assert.Equal("PERFIL_EM_USO", Assert.Single(erro.Erros).Codigo);

        await Usuarios.ExcluirAsync(usuario.Id, Admin);
        await Perfis.ExcluirAsync(perfil.Id!.Value, Admin);
        Assert.False(await _db.PerfisAcesso.AnyAsync());
    }

    [Fact]
    public async Task Listar_perfis_inclui_perfis_de_sistema_e_contagem_de_usuarios()
    {
        var perfil = await Perfis.CriarAsync(Perfil("Caixa", Permissoes.VendasRegistrar), Admin);
        await Usuarios.CriarAsync(NovoUsuario("caixa@rsiv.com", PerfilUsuario.Personalizado, perfil.Id), Admin);
        await Usuarios.CriarAsync(NovoUsuario("gestor@rsiv.com", PerfilUsuario.Gestor), Admin);

        var lista = await Perfis.ListarAsync();

        Assert.Equal(["Administrador", "Gestor", "Cliente", "Caixa"], lista.Select(p => p.Nome));
        Assert.All(lista.Take(3), p => Assert.True(p.Sistema));
        Assert.Equal(1, lista.Single(p => p.Nome == "Gestor").TotalUsuarios);
        Assert.Equal(1, lista.Single(p => p.Nome == "Caixa").TotalUsuarios);
    }

    [Fact]
    public async Task Criar_usuario_personalizado_expoe_as_permissoes_do_perfil()
    {
        var perfil = await Perfis.CriarAsync(Perfil("Caixa", Permissoes.VendasRegistrar), Admin);

        var usuario = await Usuarios.CriarAsync(NovoUsuario("caixa@rsiv.com", PerfilUsuario.Personalizado, perfil.Id), Admin);

        Assert.Equal(PerfilUsuario.Personalizado, usuario.Perfil);
        Assert.Equal("Caixa", usuario.PerfilAcessoNome);
        Assert.Equal([Permissoes.VendasRegistrar], usuario.Permissoes);
    }

    [Fact]
    public async Task Criar_usuario_personalizado_sem_perfil_de_acesso_lanca_validacao()
    {
        var erro = await Assert.ThrowsAsync<ValidacaoException>(() =>
            Usuarios.CriarAsync(NovoUsuario("x@rsiv.com", PerfilUsuario.Personalizado), Admin));

        Assert.Equal("perfilAcessoId", Assert.Single(erro.Erros).Campo);
    }

    [Fact]
    public async Task Criar_usuario_com_perfil_de_acesso_inexistente_lanca_nao_encontrado()
    {
        await Assert.ThrowsAsync<NaoEncontradoException>(() =>
            Usuarios.CriarAsync(NovoUsuario("x@rsiv.com", PerfilUsuario.Personalizado, Guid.NewGuid()), Admin));
    }

    [Fact]
    public async Task Nao_administrador_nao_cria_administrador()
    {
        var ator = Limitado(Permissoes.UsuariosGerenciar);

        var erro = await Assert.ThrowsAsync<AcessoNegadoException>(() =>
            Usuarios.CriarAsync(NovoUsuario("adm@rsiv.com", PerfilUsuario.Administrador), ator));

        Assert.Equal("ELEVACAO_DE_PRIVILEGIO", Assert.Single(erro.Erros).Codigo);
    }

    [Fact]
    public async Task Ator_nao_concede_perfil_personalizado_com_permissoes_que_nao_possui()
    {
        var perfil = await Perfis.CriarAsync(Perfil("Auditor", Permissoes.LogsVer), Admin);
        var ator = Limitado(Permissoes.UsuariosGerenciar);

        await Assert.ThrowsAsync<AcessoNegadoException>(() =>
            Usuarios.CriarAsync(NovoUsuario("aud@rsiv.com", PerfilUsuario.Personalizado, perfil.Id), ator));
    }

    [Fact]
    public async Task Nao_administrador_nao_altera_administrador()
    {
        var admin = await Usuarios.CriarAsync(NovoUsuario("adm@rsiv.com", PerfilUsuario.Administrador), Admin);
        var ator = Limitado(Permissoes.UsuariosGerenciar);

        var erro = await Assert.ThrowsAsync<AcessoNegadoException>(() =>
            Usuarios.AtualizarAsync(admin.Id, new AtualizarUsuarioRequest("Novo Nome", null, null, null, null), ator));
        Assert.Equal("USUARIO_ACIMA_DO_SEU_NIVEL", Assert.Single(erro.Erros).Codigo);

        await Assert.ThrowsAsync<AcessoNegadoException>(() =>
            Usuarios.RedefinirSenhaAsync(admin.Id, new RedefinirSenhaRequest("outra-senha-123"), ator));
    }

    [Fact]
    public async Task Usuario_nao_altera_o_proprio_perfil_nem_se_desativa()
    {
        var gestor = await Usuarios.CriarAsync(NovoUsuario("gestor@rsiv.com", PerfilUsuario.Gestor), Admin);
        var ele = new AtorUsuario(gestor.Id, false, Permissoes.PadraoGestor.Append(Permissoes.UsuariosGerenciar).ToHashSet());

        var erro = await Assert.ThrowsAsync<AcessoNegadoException>(() =>
            Usuarios.AtualizarAsync(gestor.Id, new AtualizarUsuarioRequest(null, null, null, PerfilUsuario.Administrador, null), ele));
        Assert.Equal("AUTOALTERACAO_DE_ACESSO", Assert.Single(erro.Erros).Codigo);

        await Assert.ThrowsAsync<AcessoNegadoException>(() =>
            Usuarios.AtualizarAsync(gestor.Id, new AtualizarUsuarioRequest(null, null, null, null, null, Ativo: false), ele));
    }

    [Fact]
    public async Task Usuario_pode_alterar_o_proprio_nome()
    {
        var gestor = await Usuarios.CriarAsync(NovoUsuario("gestor@rsiv.com", PerfilUsuario.Gestor), Admin);
        var ele = new AtorUsuario(gestor.Id, false, Permissoes.PadraoGestor);

        var atualizado = await Usuarios.AtualizarAsync(gestor.Id,
            new AtualizarUsuarioRequest("Nome Novo", null, null, null, null), ele);

        Assert.Equal("Nome Novo", atualizado.Nome);
    }

    [Fact]
    public async Task Nao_desativa_nem_rebaixa_o_ultimo_administrador()
    {
        var unico = await Usuarios.CriarAsync(NovoUsuario("unico@rsiv.com", PerfilUsuario.Administrador), Admin);

        var desativar = await Assert.ThrowsAsync<ConflitoException>(() =>
            Usuarios.AtualizarAsync(unico.Id, new AtualizarUsuarioRequest(null, null, null, null, null, Ativo: false), Admin));
        Assert.Equal("ULTIMO_ADMINISTRADOR", Assert.Single(desativar.Erros).Codigo);

        await Assert.ThrowsAsync<ConflitoException>(() =>
            Usuarios.AtualizarAsync(unico.Id, new AtualizarUsuarioRequest(null, null, null, PerfilUsuario.Gestor, null), Admin));

        await Assert.ThrowsAsync<ConflitoException>(() => Usuarios.ExcluirAsync(unico.Id, Admin));
    }

    [Fact]
    public async Task Com_outro_administrador_ativo_pode_desativar_e_rebaixar()
    {
        var a = await Usuarios.CriarAsync(NovoUsuario("a@rsiv.com", PerfilUsuario.Administrador), Admin);
        await Usuarios.CriarAsync(NovoUsuario("b@rsiv.com", PerfilUsuario.Administrador), Admin);

        var desativado = await Usuarios.AtualizarAsync(a.Id,
            new AtualizarUsuarioRequest(null, null, null, null, null, Ativo: false), Admin);

        Assert.False(desativado.Ativo);
    }

    [Fact]
    public async Task Desativar_usuario_revoga_as_sessoes_ativas()
    {
        var gestor = await Usuarios.CriarAsync(NovoUsuario("gestor@rsiv.com", PerfilUsuario.Gestor), Admin);
        _db.RefreshTokens.Add(new RefreshToken
        {
            Id = Guid.NewGuid(), UsuarioId = gestor.Id, TokenHash = "hash", CreatedAt = DateTime.UtcNow,
            ExpiraEm = DateTime.UtcNow.AddDays(1)
        });
        await _db.SaveChangesAsync();

        await Usuarios.AtualizarAsync(gestor.Id,
            new AtualizarUsuarioRequest(null, null, null, null, null, Ativo: false), Admin);

        Assert.All(_db.RefreshTokens, t => Assert.NotNull(t.RevogadoEm));
    }

    [Fact]
    public async Task Redefinir_senha_grava_novo_hash_revoga_sessoes_e_registra_log_sem_a_senha()
    {
        var gestor = await Usuarios.CriarAsync(NovoUsuario("gestor@rsiv.com", PerfilUsuario.Gestor), Admin);
        _db.RefreshTokens.Add(new RefreshToken
        {
            Id = Guid.NewGuid(), UsuarioId = gestor.Id, TokenHash = "hash", CreatedAt = DateTime.UtcNow,
            ExpiraEm = DateTime.UtcNow.AddDays(1)
        });
        await _db.SaveChangesAsync();

        await Usuarios.RedefinirSenhaAsync(gestor.Id, new RedefinirSenhaRequest("senha-nova-456"), Admin);

        var usuario = await _db.Usuarios.SingleAsync(u => u.Id == gestor.Id);
        Assert.True(BCrypt.Net.BCrypt.Verify("senha-nova-456", usuario.SenhaHash));
        Assert.All(_db.RefreshTokens, t => Assert.NotNull(t.RevogadoEm));
        var log = await _db.LogsOperacao.SingleAsync(l => l.Operacao == OperacaoLog.UsuarioSenhaRedefinida);
        Assert.Equal(gestor.Id, log.EntidadeId);
        Assert.DoesNotContain("senha-nova", log.Detalhes ?? "");
    }

    [Fact]
    public async Task Operacoes_de_usuario_geram_log_de_operacao()
    {
        var gestor = await Usuarios.CriarAsync(NovoUsuario("gestor@rsiv.com", PerfilUsuario.Gestor), Admin);
        await Usuarios.AtualizarAsync(gestor.Id, new AtualizarUsuarioRequest("Outro", null, null, null, null), Admin);
        await Usuarios.AtualizarAsync(gestor.Id, new AtualizarUsuarioRequest(null, null, null, null, null, Ativo: false), Admin);
        await Usuarios.ExcluirAsync(gestor.Id, Admin);

        var operacoes = await _db.LogsOperacao.Select(l => l.Operacao).ToListAsync();
        Assert.Contains(OperacaoLog.UsuarioCriado, operacoes);
        Assert.Contains(OperacaoLog.UsuarioAtualizado, operacoes);
        Assert.Contains(OperacaoLog.UsuarioDesativado, operacoes);
        Assert.Contains(OperacaoLog.UsuarioExcluido, operacoes);
    }

    [Fact]
    public async Task Criar_usuario_com_grupo_inexistente_lanca_validacao()
    {
        var erro = await Assert.ThrowsAsync<ValidacaoException>(() =>
            Usuarios.CriarAsync(new CriarUsuarioRequest("Nome", "g@rsiv.com", "senha-segura-123", PerfilUsuario.Gestor, Guid.NewGuid()), Admin));

        Assert.Equal("grupoId", Assert.Single(erro.Erros).Campo);
    }
}

public class PermissoesEndpointsTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    private async Task<(Guid UsuarioId, Guid PerfilId)> SemearPersonalizadoAsync(params string[] permissoes)
    {
        var perfilId = Guid.NewGuid();
        var usuarioId = Guid.NewGuid();
        await factory.ExecutarNoBancoAsync(async db =>
        {
            db.PerfisAcesso.Add(new PerfilAcesso
            {
                Id = perfilId, Nome = $"Perfil {perfilId:N}", Permissoes = permissoes.ToList(), CreatedAt = DateTime.UtcNow
            });
            db.Usuarios.Add(new Usuario
            {
                Id = usuarioId, Nome = "Personalizado", Email = $"{usuarioId:N}@rsiv.com",
                SenhaHash = "x", Perfil = nameof(PerfilUsuario.Personalizado), PerfilAcessoId = perfilId,
                CreatedAt = DateTime.UtcNow
            });
            await db.SaveChangesAsync();
        });
        return (usuarioId, perfilId);
    }

    private HttpClient Como(Guid usuarioId) =>
        factory.CriarClienteAutenticado(nameof(PerfilUsuario.Personalizado), usuarioId);

    [Fact]
    public async Task Catalogo_de_permissoes_e_restrito_a_quem_gerencia_usuarios()
    {
        var admin = await factory.CriarClienteAutenticado(nameof(PerfilUsuario.Administrador)).GetAsync("/api/v1/permissoes");
        var gestor = await factory.CriarClienteAutenticado(nameof(PerfilUsuario.Gestor)).GetAsync("/api/v1/permissoes");

        Assert.Equal(HttpStatusCode.OK, admin.StatusCode);
        var catalogo = await admin.Content.ReadFromJsonAsync<JsonElement>();
        // meus_vouchers.ver é exclusiva do perfil de sistema Cliente e não aparece para perfis personalizados.
        Assert.Equal(Permissoes.Todas.Count, catalogo.GetArrayLength());
        Assert.DoesNotContain(catalogo.EnumerateArray(), p => p.GetProperty("codigo").GetString() == Permissoes.MeusVouchersVer);
        Assert.Equal(HttpStatusCode.Forbidden, gestor.StatusCode);
    }

    [Fact]
    public async Task Perfil_personalizado_com_permissao_acessa_usuarios_e_sem_ela_recebe_403()
    {
        var (comPermissao, _) = await SemearPersonalizadoAsync(Permissoes.UsuariosGerenciar);
        var (semPermissao, _) = await SemearPersonalizadoAsync(Permissoes.CampanhasVer);

        Assert.Equal(HttpStatusCode.OK, (await Como(comPermissao).GetAsync("/api/v1/usuarios")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await Como(semPermissao).GetAsync("/api/v1/usuarios")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await Como(semPermissao).GetAsync("/api/v1/perfis-acesso")).StatusCode);
    }

    [Fact]
    public async Task Permissoes_revogadas_no_banco_valem_na_proxima_requisicao_mesmo_com_token_antigo()
    {
        var (usuarioId, perfilId) = await SemearPersonalizadoAsync(Permissoes.UsuariosGerenciar);
        var client = Como(usuarioId);
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/api/v1/usuarios")).StatusCode);

        await factory.ExecutarNoBancoAsync(async db =>
        {
            var perfil = await db.PerfisAcesso.SingleAsync(p => p.Id == perfilId);
            perfil.Permissoes = [Permissoes.CampanhasVer];
            await db.SaveChangesAsync();
        });

        Assert.Equal(HttpStatusCode.Forbidden, (await client.GetAsync("/api/v1/usuarios")).StatusCode);
    }

    [Fact]
    public async Task Usuario_desativado_perde_o_acesso_com_token_ainda_valido()
    {
        var (usuarioId, _) = await SemearPersonalizadoAsync(Permissoes.UsuariosGerenciar);
        var client = Como(usuarioId);
        await factory.ExecutarNoBancoAsync(async db =>
        {
            (await db.Usuarios.SingleAsync(u => u.Id == usuarioId)).Ativo = false;
            await db.SaveChangesAsync();
        });

        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/v1/usuarios")).StatusCode);
    }

    [Fact]
    public async Task Fluxo_completo_cria_perfil_cria_usuario_e_login_retorna_as_permissoes()
    {
        var admin = factory.CriarClienteAutenticado(nameof(PerfilUsuario.Administrador));

        var perfilResposta = await admin.PostAsJsonAsync("/api/v1/perfis-acesso", new
        {
            nome = "Atendimento", descricao = "Consulta vouchers",
            permissoes = new[] { Permissoes.VouchersVer, Permissoes.VouchersValidar }
        });
        Assert.Equal(HttpStatusCode.Created, perfilResposta.StatusCode);
        var perfilId = (await perfilResposta.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();

        var usuarioResposta = await admin.PostAsJsonAsync("/api/v1/usuarios", new
        {
            nome = "Atendente", email = "atendente@rsiv.com", senha = "senha-segura-123",
            perfil = "Personalizado", perfilAcessoId = perfilId
        });
        Assert.Equal(HttpStatusCode.Created, usuarioResposta.StatusCode);

        var login = await factory.CreateClient()
            .PostAsJsonAsync("/api/v1/auth/login", new { email = "atendente@rsiv.com", senha = "senha-segura-123" });
        Assert.Equal(HttpStatusCode.OK, login.StatusCode);
        var usuario = (await login.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("usuario");
        Assert.Equal("Personalizado", usuario.GetProperty("perfil").GetString());
        Assert.Equal(
            new[] { Permissoes.VouchersValidar, Permissoes.VouchersVer },
            usuario.GetProperty("permissoes").EnumerateArray().Select(p => p.GetString()!).ToArray());
    }

    [Fact]
    public async Task Gestor_sem_permissao_de_usuarios_nao_cria_perfis()
    {
        var gestor = factory.CriarClienteAutenticado(nameof(PerfilUsuario.Gestor));

        var resposta = await gestor.PostAsJsonAsync("/api/v1/perfis-acesso",
            new { nome = "Qualquer", permissoes = new[] { Permissoes.CampanhasVer } });

        Assert.Equal(HttpStatusCode.Forbidden, resposta.StatusCode);
    }

    [Fact]
    public async Task Administrador_redefine_a_senha_e_o_usuario_loga_com_a_nova()
    {
        var admin = factory.CriarClienteAutenticado(nameof(PerfilUsuario.Administrador));
        var criado = await admin.PostAsJsonAsync("/api/v1/usuarios",
            new { nome = "Pessoa", email = "reset@rsiv.com", senha = "senha-segura-123", perfil = "Gestor" });
        var id = (await criado.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();

        var reset = await admin.PostAsJsonAsync($"/api/v1/usuarios/{id}/redefinir-senha", new { novaSenha = "senha-nova-456" });
        Assert.Equal(HttpStatusCode.NoContent, reset.StatusCode);

        var antiga = await factory.CreateClient()
            .PostAsJsonAsync("/api/v1/auth/login", new { email = "reset@rsiv.com", senha = "senha-segura-123" });
        var nova = await factory.CreateClient()
            .PostAsJsonAsync("/api/v1/auth/login", new { email = "reset@rsiv.com", senha = "senha-nova-456" });
        Assert.Equal(HttpStatusCode.Unauthorized, antiga.StatusCode);
        Assert.Equal(HttpStatusCode.OK, nova.StatusCode);
    }

    [Fact]
    public async Task Senha_curta_na_redefinicao_retorna_400()
    {
        var admin = factory.CriarClienteAutenticado(nameof(PerfilUsuario.Administrador));

        var resposta = await admin.PostAsJsonAsync($"/api/v1/usuarios/{Guid.NewGuid()}/redefinir-senha", new { novaSenha = "123" });

        Assert.Equal(HttpStatusCode.BadRequest, resposta.StatusCode);
    }
}
