using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using RSIV.Application.Usuarios;
using RSIV.Application.Usuarios.DTOs;
using RSIV.Domain.Campanhas;
using RSIV.Domain.Comum;
using RSIV.Domain.Enums;
using RSIV.Domain.Exceptions;
using RSIV.Domain.Seguranca;
using RSIV.Infrastructure.Data;
using RSIV.Infrastructure.Services;
using RSIV.Tests.Infra;
using RSIV.Tests.Vendas;

namespace RSIV.Tests.Usuarios;

public class PortalClienteServiceTests
{
    private readonly AppDbContext _db = CenarioVendas.NovoBanco();
    private static readonly AtorUsuario Admin = new(Guid.NewGuid(), true, Permissoes.Todas);
    // Quem só gerencia usuários (sem as permissões do perfil Cliente) também pode criar usuários Cliente.
    private static readonly AtorUsuario SoUsuarios = new(Guid.NewGuid(), false, new HashSet<string> { Permissoes.UsuariosGerenciar });

    private UsuarioService Usuarios => new(_db, new LogOperacaoService(_db));

    private static CriarUsuarioRequest NovoCliente(string email, Guid? clienteId, Guid? grupoId = null) =>
        new("Ana Souza", email, "senha-segura-123", PerfilUsuario.Cliente, grupoId, null, clienteId);

    [Fact]
    public async Task Criar_usuario_cliente_vincula_ao_cadastro_e_concede_so_meus_vouchers()
    {
        var cenario = await CenarioVendas.SemearAsync(_db);

        var usuario = await Usuarios.CriarAsync(NovoCliente("ana@rsiv.com", cenario.ClienteId), SoUsuarios);

        Assert.Equal(PerfilUsuario.Cliente, usuario.Perfil);
        Assert.Equal(cenario.ClienteId, usuario.ClienteId);
        Assert.Equal([Permissoes.MeusVouchersVer], usuario.Permissoes);
    }

    [Fact]
    public async Task Criar_usuario_cliente_sem_cliente_retorna_validacao()
    {
        var erro = await Assert.ThrowsAsync<ValidacaoException>(() => Usuarios.CriarAsync(NovoCliente("a@rsiv.com", null), Admin));

        Assert.Equal("clienteId", erro.Erros[0].Campo);
    }

    [Fact]
    public async Task Criar_usuario_cliente_com_cliente_inexistente_retorna_nao_encontrado()
    {
        await Assert.ThrowsAsync<NaoEncontradoException>(() => Usuarios.CriarAsync(NovoCliente("a@rsiv.com", Guid.NewGuid()), Admin));
    }

    [Fact]
    public async Task Cliente_so_pode_ter_um_usuario()
    {
        var cenario = await CenarioVendas.SemearAsync(_db);
        await Usuarios.CriarAsync(NovoCliente("um@rsiv.com", cenario.ClienteId), Admin);

        var erro = await Assert.ThrowsAsync<ConflitoException>(() => Usuarios.CriarAsync(NovoCliente("dois@rsiv.com", cenario.ClienteId), Admin));

        Assert.Equal("CLIENTE_JA_POSSUI_USUARIO", erro.Erros[0].Codigo);
    }

    [Fact]
    public async Task Outros_perfis_nao_aceitam_cliente_id()
    {
        var cenario = await CenarioVendas.SemearAsync(_db);
        var request = new CriarUsuarioRequest("Gestor", "g@rsiv.com", "senha-segura-123", PerfilUsuario.Gestor, null, null, cenario.ClienteId);

        await Assert.ThrowsAsync<ValidacaoException>(() => Usuarios.CriarAsync(request, Admin));
    }

    [Fact]
    public async Task Usuario_cliente_nao_pertence_a_grupo_de_lojas()
    {
        var cenario = await CenarioVendas.SemearAsync(_db);

        await Assert.ThrowsAsync<ValidacaoException>(() =>
            Usuarios.CriarAsync(NovoCliente("a@rsiv.com", cenario.ClienteId, cenario.GrupoId), Admin));
    }

    [Fact]
    public async Task Perfil_do_usuario_cliente_nao_pode_ser_trocado()
    {
        var cenario = await CenarioVendas.SemearAsync(_db);
        var usuario = await Usuarios.CriarAsync(NovoCliente("ana@rsiv.com", cenario.ClienteId), Admin);

        var erro = await Assert.ThrowsAsync<ValidacaoException>(() =>
            Usuarios.AtualizarAsync(usuario.Id, new AtualizarUsuarioRequest(null, null, null, PerfilUsuario.Administrador, null), Admin));

        Assert.Equal("PERFIL_CLIENTE_IMUTAVEL", erro.Erros[0].Codigo);
    }

    [Fact]
    public async Task Promover_usuario_existente_para_cliente_e_rejeitado()
    {
        var gestor = await Usuarios.CriarAsync(
            new CriarUsuarioRequest("G", "g@rsiv.com", "senha-segura-123", PerfilUsuario.Gestor, null), Admin);

        var erro = await Assert.ThrowsAsync<ValidacaoException>(() =>
            Usuarios.AtualizarAsync(gestor.Id, new AtualizarUsuarioRequest(null, null, null, PerfilUsuario.Cliente, null), Admin));

        Assert.Equal("PERFIL_CLIENTE_SOMENTE_NA_CRIACAO", erro.Erros[0].Codigo);
    }

    [Fact]
    public async Task Quem_gerencia_usuarios_pode_alterar_usuario_cliente_mesmo_sem_as_permissoes_dele()
    {
        var cenario = await CenarioVendas.SemearAsync(_db);
        var usuario = await Usuarios.CriarAsync(NovoCliente("ana@rsiv.com", cenario.ClienteId), Admin);

        var atualizado = await Usuarios.AtualizarAsync(
            usuario.Id, new AtualizarUsuarioRequest(null, null, null, null, null, Ativo: false), SoUsuarios);

        Assert.False(atualizado.Ativo);
    }
}

public class PortalClienteEndpointsTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    private record Dados(Guid ClienteA, Guid ClienteB, string Sufixo);

    private async Task<Dados> SemearAsync()
    {
        Guid a = Guid.Empty, b = Guid.Empty;
        var sufixo = Guid.NewGuid().ToString("N")[..8].ToUpper();
        await factory.ExecutarNoBancoAsync(async db =>
        {
            var cenario = await CenarioVendas.SemearAsync(db);
            var outro = new Cliente
            {
                Id = Guid.NewGuid(),
                Cpf = Random.Shared.NextInt64(10_000_000_000, 99_999_999_999).ToString(),
                Nome = "Outro",
                CreatedAt = DateTime.UtcNow
            };
            db.Clientes.Add(outro);
            await db.SaveChangesAsync();

            await CenarioVendas.SemearVoucherAsync(db, cenario, $"A-DISP-{sufixo}");
            await CenarioVendas.SemearVoucherAsync(db, cenario, $"A-USADO-{sufixo}", StatusVoucher.Utilizado);
            await CenarioVendas.SemearVoucherAsync(db, cenario, $"A-VENC-{sufixo}", validade: DateTime.UtcNow.AddDays(-1));
            await CenarioVendas.SemearVoucherAsync(db, cenario, $"B-DISP-{sufixo}", clienteId: outro.Id);
            a = cenario.ClienteId;
            b = outro.Id;
        });
        return new Dados(a, b, sufixo);
    }

    private static async Task<string[]> CodigosAsync(HttpResponseMessage resposta)
    {
        var corpo = await resposta.Content.ReadFromJsonAsync<JsonElement>();
        return corpo.GetProperty("items").EnumerateArray().Select(i => i.GetProperty("codigo").GetString()!).ToArray();
    }

    [Fact]
    public async Task Cliente_lista_apenas_os_proprios_vouchers()
    {
        var dados = await SemearAsync();

        var resposta = await factory.CriarClientePortal(dados.ClienteA).GetAsync("/api/v1/meus-vouchers?pageSize=50");

        Assert.Equal(HttpStatusCode.OK, resposta.StatusCode);
        var codigos = await CodigosAsync(resposta);
        Assert.Equal(3, codigos.Length);
        Assert.All(codigos, c => Assert.StartsWith("A-", c));
    }

    [Fact]
    public async Task Filtro_de_status_expirado_considera_a_validade_vencida()
    {
        var dados = await SemearAsync();

        var resposta = await factory.CriarClientePortal(dados.ClienteA).GetAsync("/api/v1/meus-vouchers?status=Expirado");

        var codigos = await CodigosAsync(resposta);
        Assert.Equal([$"A-VENC-{dados.Sufixo}"], codigos);
    }

    [Fact]
    public async Task Cliente_ve_detalhe_do_proprio_voucher_e_recebe_404_para_o_de_outro()
    {
        var dados = await SemearAsync();
        var client = factory.CriarClientePortal(dados.ClienteA);

        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync($"/api/v1/meus-vouchers/A-DISP-{dados.Sufixo}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync($"/api/v1/meus-vouchers/B-DISP-{dados.Sufixo}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync("/api/v1/meus-vouchers/NAO-EXISTE")).StatusCode);
    }

    [Fact]
    public async Task Parametro_de_cliente_na_query_e_ignorado()
    {
        var dados = await SemearAsync();

        var resposta = await factory.CriarClientePortal(dados.ClienteA)
            .GetAsync($"/api/v1/meus-vouchers?clienteId={dados.ClienteB}&pageSize=50");

        Assert.All(await CodigosAsync(resposta), c => Assert.StartsWith("A-", c));
    }

    [Theory]
    [InlineData("/api/v1/campanhas")]
    [InlineData("/api/v1/lojas")]
    [InlineData("/api/v1/canais")]
    [InlineData("/api/v1/usuarios")]
    [InlineData("/api/v1/logs")]
    [InlineData("/api/v1/solicitacoes")]
    [InlineData("/api/v1/vouchers/QUALQUER")]
    public async Task Cliente_nao_acessa_nenhuma_outra_rota(string rota)
    {
        var dados = await SemearAsync();

        var resposta = await factory.CriarClientePortal(dados.ClienteA).GetAsync(rota);

        Assert.Equal(HttpStatusCode.Forbidden, resposta.StatusCode);
    }

    [Fact]
    public async Task Cliente_nao_lista_vouchers_de_outro_cliente_pela_rota_administrativa()
    {
        var dados = await SemearAsync();

        var resposta = await factory.CriarClientePortal(dados.ClienteA).GetAsync($"/api/v1/clientes/{dados.ClienteB}/vouchers");

        Assert.Equal(HttpStatusCode.Forbidden, resposta.StatusCode);
    }

    [Fact]
    public async Task Gestor_nao_acessa_o_portal_do_cliente()
    {
        var resposta = await factory.CriarClienteAutenticado(nameof(PerfilUsuario.Gestor)).GetAsync("/api/v1/meus-vouchers");

        Assert.Equal(HttpStatusCode.Forbidden, resposta.StatusCode);
    }

    [Fact]
    public async Task Administrador_nao_tem_acesso_ao_portal_do_cliente()
    {
        var resposta = await factory.CriarClienteAutenticado(nameof(PerfilUsuario.Administrador)).GetAsync("/api/v1/meus-vouchers");

        Assert.Equal(HttpStatusCode.Forbidden, resposta.StatusCode);
    }

    [Fact]
    public async Task Sem_token_retorna_401()
    {
        Assert.Equal(HttpStatusCode.Unauthorized, (await factory.CreateClient().GetAsync("/api/v1/meus-vouchers")).StatusCode);
    }
}
