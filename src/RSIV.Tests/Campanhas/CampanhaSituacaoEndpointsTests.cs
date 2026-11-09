using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using RSIV.Domain.Campanhas;
using RSIV.Domain.Comum;
using RSIV.Domain.Enums;
using RSIV.Infrastructure.Data;
using RSIV.Tests.Infra;

namespace RSIV.Tests.Campanhas;

public class CampanhaSituacaoEndpointsTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    [Fact]
    public async Task Listagem_de_campanhas_exige_permissao_campanhas_ver()
    {
        var gestor = factory.CriarClienteAutenticado("Gestor");
        var semPermissao = factory.CriarClienteAutenticado("Aplicacao");

        Assert.Equal(HttpStatusCode.OK, (await gestor.GetAsync("/api/v1/campanhas")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await semPermissao.GetAsync("/api/v1/campanhas")).StatusCode);
    }

    [Fact]
    public async Task Listagem_filtra_por_situacao_calculada()
    {
        var sufixo = Guid.NewGuid().ToString("N");
        await factory.ExecutarNoBancoAsync(db => SemearCampanhasComTodasSituacoesAsync(db, sufixo));
        var administrador = factory.CriarClienteAutenticado("Administrador");

        var resposta = await administrador.GetFromJsonAsync<JsonElement>("/api/v1/campanhas?situacao=ativa&pageSize=100");

        var itens = resposta.GetProperty("items").EnumerateArray().ToList();
        Assert.All(itens, i => Assert.Equal("Ativa", i.GetProperty("situacao").GetString()));
        Assert.Contains(itens, i => i.GetProperty("nome").GetString() == $"Ativa {sufixo}");
    }

    [Fact]
    public async Task Listagem_sem_filtro_informa_a_situacao_de_cada_campanha()
    {
        var sufixo = Guid.NewGuid().ToString("N");
        await factory.ExecutarNoBancoAsync(db => SemearCampanhasComTodasSituacoesAsync(db, sufixo));
        var administrador = factory.CriarClienteAutenticado("Administrador");

        var resposta = await administrador.GetFromJsonAsync<JsonElement>("/api/v1/campanhas?pageSize=100");

        var situacoes = resposta.GetProperty("items").EnumerateArray()
            .ToDictionary(i => i.GetProperty("nome").GetString()!, i => i.GetProperty("situacao").GetString());
        Assert.Equal("Inativa", situacoes[$"Inativa {sufixo}"]);
        Assert.Equal("Agendada", situacoes[$"Agendada {sufixo}"]);
        Assert.Equal("Ativa", situacoes[$"Ativa {sufixo}"]);
        Assert.Equal("Encerrada", situacoes[$"Encerrada {sufixo}"]);
    }

    [Fact]
    public async Task Situacao_invalida_retorna_400_apontando_o_campo()
    {
        var administrador = factory.CriarClienteAutenticado("Administrador");

        var resposta = await administrador.GetAsync("/api/v1/campanhas?situacao=qualquer");

        Assert.Equal(HttpStatusCode.BadRequest, resposta.StatusCode);
        var erro = Assert.Single(await RespostaErro.LerErrosAsync(resposta));
        Assert.Equal("SITUACAO_INVALIDA", erro.Codigo());
        Assert.Equal("situacao", erro.Campo());
    }

    [Fact]
    public async Task Paginacao_respeita_limites_minimo_e_maximo()
    {
        var administrador = factory.CriarClienteAutenticado("Administrador");

        var minimo = await administrador.GetFromJsonAsync<JsonElement>("/api/v1/campanhas?page=-3&pageSize=0");
        Assert.Equal(1, minimo.GetProperty("page").GetInt32());
        Assert.Equal(1, minimo.GetProperty("pageSize").GetInt32());

        var maximo = await administrador.GetFromJsonAsync<JsonElement>("/api/v1/campanhas?pageSize=1000");
        Assert.Equal(100, maximo.GetProperty("pageSize").GetInt32());
    }

    [Fact]
    public async Task Pendencias_de_campanha_completa_retornam_lista_vazia()
    {
        var campanhaId = Guid.NewGuid();
        await factory.ExecutarNoBancoAsync(db => SemearCampanhaAsync(db, campanhaId, "Completa", completa: true, publicada: false));
        var gestor = factory.CriarClienteAutenticado("Gestor");

        var resposta = await gestor.GetFromJsonAsync<JsonElement>($"/api/v1/campanhas/{campanhaId}/pendencias");

        Assert.Equal(JsonValueKind.Array, resposta.ValueKind);
        Assert.Empty(resposta.EnumerateArray());
    }

    [Fact]
    public async Task Pendencias_de_campanha_incompleta_listam_o_que_falta()
    {
        var campanhaId = Guid.NewGuid();
        await factory.ExecutarNoBancoAsync(db => SemearCampanhaAsync(db, campanhaId, "Incompleta", completa: false, publicada: false));
        var gestor = factory.CriarClienteAutenticado("Gestor");

        var resposta = await gestor.GetAsync($"/api/v1/campanhas/{campanhaId}/pendencias");

        Assert.Equal(HttpStatusCode.OK, resposta.StatusCode);
        var pendencias = await resposta.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Contains(pendencias.EnumerateArray(), p => p.GetProperty("campo").GetString() == "regras");
        Assert.Contains(pendencias.EnumerateArray(), p => p.GetProperty("campo").GetString() == "valorMinimo");
    }

    [Fact]
    public async Task Pendencias_de_campanha_inexistente_retorna_404()
    {
        var gestor = factory.CriarClienteAutenticado("Gestor");

        var resposta = await gestor.GetAsync($"/api/v1/campanhas/{Guid.NewGuid()}/pendencias");

        Assert.Equal(HttpStatusCode.NotFound, resposta.StatusCode);
        Assert.Equal("CAMPANHA_NAO_ENCONTRADA", Assert.Single(await RespostaErro.LerErrosAsync(resposta)).Codigo());
    }

    private static async Task SemearCampanhasComTodasSituacoesAsync(AppDbContext db, string sufixo)
    {
        var hoje = DateTime.UtcNow.Date;
        await SemearCampanhaAsync(db, Guid.NewGuid(), $"Inativa {sufixo}", completa: false, publicada: false, hoje.AddDays(-1), hoje.AddDays(5));
        await SemearCampanhaAsync(db, Guid.NewGuid(), $"Agendada {sufixo}", completa: false, publicada: true, hoje.AddDays(1), hoje.AddDays(5));
        await SemearCampanhaAsync(db, Guid.NewGuid(), $"Ativa {sufixo}", completa: false, publicada: true, hoje.AddDays(-1), hoje.AddDays(1));
        await SemearCampanhaAsync(db, Guid.NewGuid(), $"Encerrada {sufixo}", completa: false, publicada: true, hoje.AddDays(-5), hoje.AddDays(-1));
    }

    private static async Task SemearCampanhaAsync(
        AppDbContext db,
        Guid campanhaId,
        string nome,
        bool completa,
        bool publicada,
        DateTime? inicio = null,
        DateTime? fim = null)
    {
        var agora = DateTime.UtcNow;
        var beneficio = new TipoBeneficio { Id = Guid.NewGuid(), Codigo = nome, Nome = "Desconto", CreatedAt = agora };
        var campanha = new Campanha
        {
            Id = campanhaId,
            Nome = nome,
            DataInicio = inicio ?? agora.Date,
            DataFim = fim ?? agora.Date.AddDays(10),
            Status = StatusCampanha.Aprovada,
            DataPublicacao = publicada ? agora : null,
            TipoBeneficio = beneficio,
            CreatedAt = agora
        };

        if (completa)
        {
            campanha.Restricao = new RestricaoCampanha
            {
                Id = Guid.NewGuid(),
                ValorMinimo = 100,
                LimiteUsoCliente = 2,
                DataInicioValidade = agora,
                DataFimValidade = agora.AddDays(10)
            };
            campanha.Regras.Add(new CampanhaRegra
            {
                Id = Guid.NewGuid(),
                TipoRegra = new TipoRegra { Id = Guid.NewGuid(), Codigo = TipoRegraCodigo.ValorMinimo, Nome = "Valor mínimo", CreatedAt = agora },
                Valor = 10,
                CreatedAt = agora
            });
        }

        db.Campanhas.Add(campanha);
        await db.SaveChangesAsync();
    }

    [Fact]
    public async Task Nao_existe_endpoint_para_alterar_status_diretamente()
    {
        var gestor = factory.CriarClienteAutenticado("Gestor");

        var resposta = await gestor.PatchAsJsonAsync($"/api/v1/campanhas/{Guid.NewGuid()}/status", new { novoStatus = "Ativa" });

        Assert.Equal(HttpStatusCode.NotFound, resposta.StatusCode);
    }
}
