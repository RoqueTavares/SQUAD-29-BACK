using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using RSIV.Domain.Comum;
using RSIV.Domain.Enums;
using RSIV.Tests.Infra;
using RSIV.Tests.Vendas;

namespace RSIV.Tests.Campanhas;

public class CampanhaReativarEndpointsTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    private async Task<Guid> SemearCampanhaAsync(bool publicada = true, int fimEmDias = 30)
    {
        Cenario? cenario = null;
        await factory.ExecutarNoBancoAsync(async db =>
            cenario = await CenarioVendas.SemearAsync(db, publicada: publicada, fimEmDias: fimEmDias));
        return cenario!.CampanhaId;
    }

    [Fact]
    public async Task Inativar_e_reativar_alternam_a_situacao_da_campanha()
    {
        var id = await SemearCampanhaAsync();
        var http = factory.CriarClienteAutenticado("Gestor");

        var inativa = await (await http.PostAsync($"/api/v1/campanhas/{id}/inativar", null))
            .Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("Inativa", inativa.GetProperty("situacao").GetString());

        var reativada = await (await http.PostAsync($"/api/v1/campanhas/{id}/reativar", null))
            .Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("Ativa", reativada.GetProperty("situacao").GetString());
    }

    [Fact]
    public async Task Reativar_registra_no_log_com_o_usuario()
    {
        var id = await SemearCampanhaAsync();
        var usuarioId = Guid.NewGuid();
        var http = factory.CriarClienteAutenticado("Administrador", usuarioId);
        await http.PostAsync($"/api/v1/campanhas/{id}/inativar", null);

        await http.PostAsync($"/api/v1/campanhas/{id}/reativar", null);

        await factory.ExecutarNoBancoAsync(async db =>
        {
            var operacoes = await db.LogsOperacao
                .Where(l => l.EntidadeId == id && l.UsuarioId == usuarioId)
                .Select(l => l.Operacao)
                .ToListAsync();
            Assert.Contains(OperacaoLog.CampanhaAtivada, operacoes);
        });
    }

    [Fact]
    public async Task Reativar_campanha_que_nao_esta_inativa_retorna_409()
    {
        var id = await SemearCampanhaAsync();
        var http = factory.CriarClienteAutenticado("Gestor");

        var resposta = await http.PostAsync($"/api/v1/campanhas/{id}/reativar", null);

        Assert.Equal(HttpStatusCode.Conflict, resposta.StatusCode);
        Assert.Equal("CAMPANHA_NAO_INATIVA", Assert.Single(await RespostaErro.LerErrosAsync(resposta)).Codigo());
    }

    [Fact]
    public async Task Reativar_campanha_com_periodo_encerrado_retorna_409()
    {
        var id = await SemearCampanhaAsync(fimEmDias: -1);
        await factory.ExecutarNoBancoAsync(async db =>
        {
            var campanha = await db.Campanhas.SingleAsync(c => c.Id == id);
            campanha.Status = StatusCampanha.Inativa;
            await db.SaveChangesAsync();
        });
        var http = factory.CriarClienteAutenticado("Gestor");

        var resposta = await http.PostAsync($"/api/v1/campanhas/{id}/reativar", null);

        Assert.Equal(HttpStatusCode.Conflict, resposta.StatusCode);
        Assert.Equal("CAMPANHA_ENCERRADA", Assert.Single(await RespostaErro.LerErrosAsync(resposta)).Codigo());
    }

    [Fact]
    public async Task Campanha_inexistente_retorna_404()
    {
        var http = factory.CriarClienteAutenticado("Gestor");

        var resposta = await http.PostAsync($"/api/v1/campanhas/{Guid.NewGuid()}/reativar", null);

        Assert.Equal(HttpStatusCode.NotFound, resposta.StatusCode);
    }

    [Fact]
    public async Task Exige_permissao_campanhas_editar()
    {
        var id = await SemearCampanhaAsync();
        var http = factory.CriarClienteAutenticado("Aplicacao");

        var resposta = await http.PostAsync($"/api/v1/campanhas/{id}/reativar", null);

        Assert.Equal(HttpStatusCode.Forbidden, resposta.StatusCode);
    }
}
