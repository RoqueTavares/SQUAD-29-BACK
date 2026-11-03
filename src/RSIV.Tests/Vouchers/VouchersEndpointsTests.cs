using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using RSIV.Domain.Campanhas;
using RSIV.Tests.Infra;
using RSIV.Tests.Vendas;

namespace RSIV.Tests.Vouchers;

public class VouchersEndpointsTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    private async Task<(Cenario Cenario, string Prefixo)> SemearComQuatroVouchersAsync()
    {
        Cenario? cenario = null;
        var prefixo = Guid.NewGuid().ToString("N")[..8];
        await factory.ExecutarNoBancoAsync(async db =>
        {
            cenario = await CenarioVendas.SemearAsync(db);
            var agora = DateTime.UtcNow;
            await CenarioVendas.SemearVoucherAsync(db, cenario, $"{prefixo}-DISP", validade: agora.AddDays(5));
            await CenarioVendas.SemearVoucherAsync(db, cenario, $"{prefixo}-VENC", validade: agora.AddDays(-1));
            await CenarioVendas.SemearVoucherAsync(db, cenario, $"{prefixo}-USADO", StatusVoucher.Utilizado, agora.AddDays(5));
            await CenarioVendas.SemearVoucherAsync(db, cenario, $"{prefixo}-CANC", StatusVoucher.Cancelado, agora.AddDays(5));
        });
        return (cenario!, prefixo);
    }

    private static Dictionary<string, string?> StatusPorCodigo(JsonElement resposta) =>
        resposta.GetProperty("items").EnumerateArray()
            .ToDictionary(i => i.GetProperty("codigo").GetString()!, i => i.GetProperty("status").GetString());

    [Fact]
    public async Task Lista_os_vouchers_do_cliente_calculando_o_status_expirado()
    {
        var (cenario, p) = await SemearComQuatroVouchersAsync();
        var http = factory.CriarClienteAutenticado("Administrador");

        var resposta = await http.GetFromJsonAsync<JsonElement>($"/api/v1/clientes/{cenario.ClienteId}/vouchers");

        var status = StatusPorCodigo(resposta);
        Assert.Equal(StatusVoucher.Disponivel, status[$"{p}-DISP"]);
        Assert.Equal(StatusVoucher.Expirado, status[$"{p}-VENC"]);   // continua "Disponível" no banco
        Assert.Equal(StatusVoucher.Utilizado, status[$"{p}-USADO"]);
        Assert.Equal(StatusVoucher.Cancelado, status[$"{p}-CANC"]);
        Assert.Equal(4, resposta.GetProperty("total").GetInt32());
    }

    [Theory]
    [InlineData("expirado", "VENC")]
    [InlineData("Disponível", "DISP")]
    [InlineData("disponivel", "DISP")]
    [InlineData("utilizado", "USADO")]
    [InlineData("cancelado", "CANC")]
    public async Task Filtra_por_status_inclusive_o_derivado(string filtro, string sufixoEsperado)
    {
        var (cenario, p) = await SemearComQuatroVouchersAsync();
        var http = factory.CriarClienteAutenticado("Gestor");

        var resposta = await http.GetFromJsonAsync<JsonElement>(
            $"/api/v1/clientes/{cenario.ClienteId}/vouchers?status={Uri.EscapeDataString(filtro)}");

        var item = Assert.Single(resposta.GetProperty("items").EnumerateArray());
        Assert.Equal($"{p}-{sufixoEsperado}", item.GetProperty("codigo").GetString());
    }

    [Fact]
    public async Task Pagina_os_resultados()
    {
        var (cenario, _) = await SemearComQuatroVouchersAsync();
        var http = factory.CriarClienteAutenticado("Administrador");

        var pagina2 = await http.GetFromJsonAsync<JsonElement>($"/api/v1/clientes/{cenario.ClienteId}/vouchers?page=2&pageSize=3");

        Assert.Equal(4, pagina2.GetProperty("total").GetInt32());
        Assert.Equal(2, pagina2.GetProperty("page").GetInt32());
        Assert.Equal(3, pagina2.GetProperty("pageSize").GetInt32());
        Assert.Single(pagina2.GetProperty("items").EnumerateArray());
    }

    [Fact]
    public async Task Status_invalido_retorna_400_apontando_o_campo()
    {
        var (cenario, _) = await SemearComQuatroVouchersAsync();
        var http = factory.CriarClienteAutenticado("Administrador");

        var resposta = await http.GetAsync($"/api/v1/clientes/{cenario.ClienteId}/vouchers?status=qualquer");

        Assert.Equal(HttpStatusCode.BadRequest, resposta.StatusCode);
        var erro = Assert.Single(await RespostaErro.LerErrosAsync(resposta));
        Assert.Equal("STATUS_INVALIDO", erro.Codigo());
        Assert.Equal("status", erro.Campo());
    }

    [Fact]
    public async Task Cliente_inexistente_retorna_404()
    {
        var http = factory.CriarClienteAutenticado("Administrador");

        var resposta = await http.GetAsync($"/api/v1/clientes/{Guid.NewGuid()}/vouchers");

        Assert.Equal(HttpStatusCode.NotFound, resposta.StatusCode);
        Assert.Equal("CLIENTE_NAO_ENCONTRADO", Assert.Single(await RespostaErro.LerErrosAsync(resposta)).Codigo());
    }

    [Fact]
    public async Task Detalhe_traz_campanha_de_origem_validade_e_restricoes()
    {
        var (cenario, p) = await SemearComQuatroVouchersAsync();
        await factory.ExecutarNoBancoAsync(async db =>
        {
            db.RestricoesCampanha.Add(new RestricaoCampanha
            {
                Id = Guid.NewGuid(), CampanhaId = cenario.CampanhaId, ValorMinimo = 80m, LimiteUsoCliente = 2
            });
            await db.SaveChangesAsync();
        });
        var http = factory.CriarClienteAutenticado("Administrador");

        var resposta = await http.GetFromJsonAsync<JsonElement>($"/api/v1/vouchers/{p}-DISP");

        Assert.Equal($"{p}-DISP", resposta.GetProperty("codigo").GetString());
        Assert.Equal(StatusVoucher.Disponivel, resposta.GetProperty("status").GetString());
        Assert.NotEqual(JsonValueKind.Null, resposta.GetProperty("dataValidade").ValueKind);
        var campanha = resposta.GetProperty("campanha");
        Assert.Equal(cenario.CampanhaId, campanha.GetProperty("id").GetGuid());
        Assert.Equal("PERCENTUAL", campanha.GetProperty("unidadeValor").GetString());
        Assert.Equal(10m, campanha.GetProperty("valorBeneficio").GetDecimal());
        var restricoes = resposta.GetProperty("restricoes");
        Assert.Equal(80m, restricoes.GetProperty("valorMinimo").GetDecimal());
        Assert.Equal(2, restricoes.GetProperty("limiteUsoCliente").GetInt32());
        Assert.Contains(restricoes.GetProperty("canalIds").EnumerateArray(), c => c.GetGuid() == cenario.CanalId);
    }

    [Fact]
    public async Task Detalhe_de_voucher_vencido_mostra_expirado()
    {
        var (_, p) = await SemearComQuatroVouchersAsync();
        var http = factory.CriarClienteAutenticado("Administrador");

        var resposta = await http.GetFromJsonAsync<JsonElement>($"/api/v1/vouchers/{p}-VENC");

        Assert.Equal(StatusVoucher.Expirado, resposta.GetProperty("status").GetString());
    }

    [Fact]
    public async Task Codigo_inexistente_retorna_404()
    {
        var http = factory.CriarClienteAutenticado("Administrador");

        var resposta = await http.GetAsync("/api/v1/vouchers/NAO-EXISTE");

        Assert.Equal(HttpStatusCode.NotFound, resposta.StatusCode);
        Assert.Equal("VOUCHER_NAO_ENCONTRADO", Assert.Single(await RespostaErro.LerErrosAsync(resposta)).Codigo());
    }
}
