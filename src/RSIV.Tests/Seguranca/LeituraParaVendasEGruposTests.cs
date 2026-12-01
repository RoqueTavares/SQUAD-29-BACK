using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using RSIV.Application.GruposLojas.DTOs;
using RSIV.Domain.Comum;
using RSIV.Domain.Enums;
using RSIV.Domain.Exceptions;
using RSIV.Domain.Seguranca;
using RSIV.Infrastructure.Data;
using RSIV.Infrastructure.Services;
using RSIV.Tests.Infra;
using RSIV.Tests.Vendas;

namespace RSIV.Tests.Seguranca;

// Quem registra vendas precisa LER lojas, canais, tipos, grupos e clientes (Nova venda), mas não alterá-los.
public class LeituraParaVendasEndpointsTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    private async Task<HttpClient> SomenteVendasAsync()
    {
        var perfilId = Guid.NewGuid();
        var usuarioId = Guid.NewGuid();
        await factory.ExecutarNoBancoAsync(async db =>
        {
            db.PerfisAcesso.Add(new PerfilAcesso
            {
                Id = perfilId, Nome = $"Vendas {perfilId:N}", Permissoes = [Permissoes.VendasRegistrar], CreatedAt = DateTime.UtcNow
            });
            db.Usuarios.Add(new Usuario
            {
                Id = usuarioId, Nome = "Caixa", Email = $"{usuarioId:N}@rsiv.com", SenhaHash = "x",
                Perfil = nameof(PerfilUsuario.Personalizado), PerfilAcessoId = perfilId, CreatedAt = DateTime.UtcNow
            });
            await db.SaveChangesAsync();
        });
        return factory.CriarClienteAutenticado(nameof(PerfilUsuario.Personalizado), usuarioId);
    }

    [Theory]
    [InlineData("/api/v1/lojas")]
    [InlineData("/api/v1/canais")]
    [InlineData("/api/v1/tipos-beneficio")]
    [InlineData("/api/v1/tipos-regra")]
    [InlineData("/api/v1/campos-parametro")]
    [InlineData("/api/v1/grupos-lojas")]
    public async Task Perfil_de_vendas_le_os_cadastros_usados_em_nova_venda(string rota)
    {
        var resposta = await (await SomenteVendasAsync()).GetAsync(rota);

        Assert.Equal(HttpStatusCode.OK, resposta.StatusCode);
    }

    [Theory]
    [InlineData("/api/v1/lojas")]
    [InlineData("/api/v1/canais")]
    [InlineData("/api/v1/tipos-beneficio")]
    [InlineData("/api/v1/grupos-lojas")]
    public async Task Perfil_de_vendas_nao_escreve_nos_cadastros(string rota)
    {
        var resposta = await (await SomenteVendasAsync()).PostAsJsonAsync(rota, new { nome = "X" });

        Assert.Equal(HttpStatusCode.Forbidden, resposta.StatusCode);
    }

    [Fact]
    public async Task Perfil_de_vendas_nao_ve_campanhas_nem_logs()
    {
        var client = await SomenteVendasAsync();

        Assert.Equal(HttpStatusCode.Forbidden, (await client.GetAsync("/api/v1/campanhas")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await client.GetAsync("/api/v1/logs")).StatusCode);
    }

    [Fact]
    public async Task Perfil_de_vendas_busca_cliente_por_cpf_com_ou_sem_mascara()
    {
        string cpf = "";
        await factory.ExecutarNoBancoAsync(async db =>
            cpf = (await db.Clientes.FindAsync((await CenarioVendas.SemearAsync(db)).ClienteId))!.Cpf);
        var client = await SomenteVendasAsync();

        var puro = await client.GetAsync($"/api/v1/clientes?cpf={cpf}");
        var mascarado = await client.GetAsync($"/api/v1/clientes?cpf={cpf[..3]}.{cpf[3..6]}.{cpf[6..9]}-{cpf[9..]}");

        Assert.Equal(HttpStatusCode.OK, puro.StatusCode);
        Assert.Equal(HttpStatusCode.OK, mascarado.StatusCode);
        // Sem clientes.gerenciar, o CPF volta mascarado (LGPD: não expor o documento completo ao PDV).
        Assert.Equal($"***.{cpf[3..6]}.{cpf[6..9]}-**",
            (await puro.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("cpf").GetString());
    }

    [Fact]
    public async Task Gestor_recebe_cpf_completo_e_nome_inteiro_na_busca()
    {
        string cpf = "", nome = "";
        await factory.ExecutarNoBancoAsync(async db =>
        {
            var cliente = await db.Clientes.FindAsync((await CenarioVendas.SemearAsync(db)).ClienteId);
            cpf = cliente!.Cpf;
            nome = cliente.Nome;
        });
        var gestor = factory.CriarClienteAutenticado("Gestor");

        var corpo = await (await gestor.GetAsync($"/api/v1/clientes?cpf={cpf}")).Content.ReadFromJsonAsync<JsonElement>();

        Assert.Equal(cpf, corpo.GetProperty("cpf").GetString());
        Assert.Equal(nome, corpo.GetProperty("nome").GetString());
    }

    [Fact]
    public async Task Busca_por_cpf_inexistente_retorna_404_e_cpf_invalido_400()
    {
        var client = await SomenteVendasAsync();

        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync("/api/v1/clientes?cpf=00000000001")).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await client.GetAsync("/api/v1/clientes?cpf=123")).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await client.GetAsync("/api/v1/clientes")).StatusCode);
    }

    [Fact]
    public async Task Cliente_do_portal_nao_busca_clientes_por_cpf()
    {
        var resposta = await factory.CriarClientePortal(Guid.NewGuid()).GetAsync("/api/v1/clientes?cpf=52998224725");

        Assert.Equal(HttpStatusCode.Forbidden, resposta.StatusCode);
    }
}

public class GruposLojasCrudEndpointsTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    private HttpClient Admin() => factory.CriarClienteAutenticado(nameof(PerfilUsuario.Administrador));

    [Fact]
    public async Task Crud_completo_registra_log_de_operacao()
    {
        var client = Admin();
        var nome = $"Grupo {Guid.NewGuid():N}";

        var criado = await client.PostAsJsonAsync("/api/v1/grupos-lojas", new { nome });
        Assert.Equal(HttpStatusCode.Created, criado.StatusCode);
        var id = (await criado.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();

        var editado = await client.PutAsJsonAsync($"/api/v1/grupos-lojas/{id}", new { nome = nome + " v2" });
        Assert.Equal(HttpStatusCode.OK, editado.StatusCode);

        Assert.Equal(HttpStatusCode.NoContent, (await client.DeleteAsync($"/api/v1/grupos-lojas/{id}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync($"/api/v1/grupos-lojas/{id}")).StatusCode);

        await factory.ExecutarNoBancoAsync(async db =>
        {
            var operacoes = await db.LogsOperacao.Where(l => l.EntidadeId == id).Select(l => l.Operacao).ToListAsync();
            Assert.Contains(OperacaoLog.GrupoLojasCriado, operacoes);
            Assert.Contains(OperacaoLog.GrupoLojasAtualizado, operacoes);
            Assert.Contains(OperacaoLog.GrupoLojasExcluido, operacoes);
        });
    }

    [Fact]
    public async Task Excluir_grupo_com_lojas_retorna_409()
    {
        var grupoId = Guid.Empty;
        await factory.ExecutarNoBancoAsync(async db => grupoId = (await CenarioVendas.SemearAsync(db)).GrupoId);

        var resposta = await Admin().DeleteAsync($"/api/v1/grupos-lojas/{grupoId}");

        Assert.Equal(HttpStatusCode.Conflict, resposta.StatusCode);
    }

    [Fact]
    public async Task Nome_duplicado_retorna_409()
    {
        var client = Admin();
        var nome = $"Grupo {Guid.NewGuid():N}";
        await client.PostAsJsonAsync("/api/v1/grupos-lojas", new { nome });

        var resposta = await client.PostAsJsonAsync("/api/v1/grupos-lojas", new { nome = nome.ToUpper() });

        Assert.Equal(HttpStatusCode.Conflict, resposta.StatusCode);
    }

    [Fact]
    public async Task Gestor_nao_cria_grupo()
    {
        var resposta = await factory.CriarClienteAutenticado(nameof(PerfilUsuario.Gestor))
            .PostAsJsonAsync("/api/v1/grupos-lojas", new { nome = "Qualquer" });

        Assert.Equal(HttpStatusCode.Forbidden, resposta.StatusCode);
    }
}

public class GrupoLojasValidacaoTests
{
    private readonly AppDbContext _db = CenarioVendas.NovoBanco();
    private GrupoLojasService Servico => new(_db);

    [Fact]
    public async Task Nome_acima_de_200_caracteres_e_rejeitado()
    {
        await Assert.ThrowsAsync<ValidacaoException>(() => Servico.CriarAsync(new CriarGrupoLojasRequest(new string('a', 201))));
    }

    [Fact]
    public async Task Nome_duplicado_ignorando_caixa_retorna_conflito_na_criacao_e_na_edicao()
    {
        await Servico.CriarAsync(new CriarGrupoLojasRequest("Alpha"));
        var beta = await Servico.CriarAsync(new CriarGrupoLojasRequest("Beta"));

        await Assert.ThrowsAsync<ConflitoException>(() => Servico.CriarAsync(new CriarGrupoLojasRequest("  alpha ")));
        await Assert.ThrowsAsync<ConflitoException>(() => Servico.AtualizarAsync(beta.Id, new AtualizarGrupoLojasRequest("ALPHA")));
    }

    [Fact]
    public async Task Renomear_para_o_proprio_nome_com_outra_caixa_e_permitido()
    {
        var grupo = await Servico.CriarAsync(new CriarGrupoLojasRequest("Alpha"));

        var atualizado = await Servico.AtualizarAsync(grupo.Id, new AtualizarGrupoLojasRequest("ALPHA"));

        Assert.Equal("ALPHA", atualizado!.Nome);
    }
}
