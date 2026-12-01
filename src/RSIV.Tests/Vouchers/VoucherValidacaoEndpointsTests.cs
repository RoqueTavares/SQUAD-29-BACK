using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using RSIV.Api.Seguranca;
using RSIV.Application.Seguranca;
using RSIV.Domain.Campanhas;
using RSIV.Domain.Comum;
using RSIV.Tests.Infra;
using RSIV.Tests.Vendas;

namespace RSIV.Tests.Vouchers;

public class VoucherValidacaoEndpointsTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    private const string Rota = "/api/v1/vouchers/validar";

    private static object Pedido(
        Cenario cenario,
        string? codigoVoucher,
        decimal valorTotal = 200m,
        Guid? canalId = null) => new
    {
        clienteId = cenario.ClienteId,
        lojaId = cenario.LojaId,
        canalId = canalId ?? cenario.CanalId,
        codigoVoucher,
        valorTotal,
        itens = new[]
        {
            new
            {
                produtoId = Guid.NewGuid(),
                categoriaId = (Guid?)null,
                descricao = "Item",
                quantidade = 1,
                valorUnitario = valorTotal
            }
        }
    };

    private async Task<Cenario> SemearAsync(
        string unidade = "PERCENTUAL",
        decimal beneficio = 10m,
        decimal? valorMinimoDaRegra = null)
    {
        Cenario? cenario = null;
        await factory.ExecutarNoBancoAsync(async db => cenario = await CenarioVendas.SemearAsync(
            db, unidade, beneficio, valorMinimoDaRegra));
        return cenario!;
    }

    private async Task<Guid> SemearVoucherAsync(
        Cenario cenario,
        string codigo,
        string status = StatusVoucher.Disponivel,
        DateTime? validade = null,
        Guid? clienteId = null)
    {
        var voucherId = Guid.Empty;
        await factory.ExecutarNoBancoAsync(async db => voucherId = await CenarioVendas.SemearVoucherAsync(
            db, cenario, codigo, status, validade, clienteId));
        return voucherId;
    }

    [Fact]
    public async Task Aprova_voucher_disponivel_e_devolve_o_beneficio_sem_alterar_o_voucher()
    {
        var cenario = await SemearAsync("PERCENTUAL", 10m);
        var codigo = $"OK-{Guid.NewGuid():N}";
        var voucherId = await SemearVoucherAsync(cenario, codigo);
        var http = factory.CriarClienteAutenticado("Administrador");

        var resposta = await http.PostAsJsonAsync(Rota, Pedido(cenario, codigo, 200m));

        Assert.Equal(HttpStatusCode.OK, resposta.StatusCode);
        var corpo = await resposta.Content.ReadFromJsonAsync<JsonElement>();
        Assert.True(corpo.GetProperty("aprovado").GetBoolean());
        Assert.Empty(corpo.GetProperty("motivos").EnumerateArray());
        Assert.Equal(200m, corpo.GetProperty("valorTotal").GetDecimal());
        Assert.Equal(20m, corpo.GetProperty("desconto").GetDecimal());
        Assert.Equal(180m, corpo.GetProperty("valorFinal").GetDecimal());

        var beneficio = corpo.GetProperty("beneficio");
        Assert.Equal("PERCENTUAL", beneficio.GetProperty("unidadeValor").GetString());
        Assert.Equal(10m, beneficio.GetProperty("valorBeneficio").GetDecimal());
        Assert.Equal(20m, beneficio.GetProperty("desconto").GetDecimal());
        Assert.Equal(180m, beneficio.GetProperty("valorFinal").GetDecimal());

        await factory.ExecutarNoBancoAsync(async db =>
        {
            var voucher = await db.Vouchers.AsNoTracking().SingleAsync(v => v.Id == voucherId);
            Assert.Equal(StatusVoucher.Disponivel, voucher.Status);
            Assert.Null(voucher.DataUtilizacao);
            Assert.False(await db.VouchersHistorico.AnyAsync(h => h.VoucherId == voucherId));
        });
    }

    [Fact]
    public async Task Rejeita_voucher_expirado_com_motivo_e_sem_desconto()
    {
        var cenario = await SemearAsync();
        var codigo = $"EXP-{Guid.NewGuid():N}";
        await SemearVoucherAsync(cenario, codigo, validade: DateTime.UtcNow.AddDays(-1));
        var http = factory.CriarClienteAutenticado("Gestor");

        var resposta = await http.PostAsJsonAsync(Rota, Pedido(cenario, codigo));

        Assert.Equal(HttpStatusCode.OK, resposta.StatusCode);
        var corpo = await resposta.Content.ReadFromJsonAsync<JsonElement>();
        Assert.False(corpo.GetProperty("aprovado").GetBoolean());
        Assert.Equal(0m, corpo.GetProperty("desconto").GetDecimal());
        Assert.Equal(200m, corpo.GetProperty("valorFinal").GetDecimal());
        Assert.Contains(corpo.GetProperty("motivos").EnumerateArray(),
            m => m.GetProperty("codigo").GetString() == "VOUCHER_EXPIRADO");
    }

    [Fact]
    public async Task Rejeita_voucher_de_outro_cliente_e_codigo_inexistente()
    {
        var cenario = await SemearAsync();
        var alheio = $"ALHEIO-{Guid.NewGuid():N}";
        await SemearVoucherAsync(cenario, alheio, clienteId: Guid.NewGuid());
        var http = factory.CriarClienteAutenticado("Administrador");

        var respostaAlheio = await http.PostAsJsonAsync(Rota, Pedido(cenario, alheio));
        var respostaInexistente = await http.PostAsJsonAsync(Rota, Pedido(cenario, "NAO-EXISTE"));

        Assert.Equal(HttpStatusCode.OK, respostaAlheio.StatusCode);
        var corpoAlheio = await respostaAlheio.Content.ReadFromJsonAsync<JsonElement>();
        Assert.False(corpoAlheio.GetProperty("aprovado").GetBoolean());
        Assert.Contains(corpoAlheio.GetProperty("motivos").EnumerateArray(),
            m => m.GetProperty("codigo").GetString() == "VOUCHER_INVALIDO");
        Assert.Equal(JsonValueKind.Null, corpoAlheio.GetProperty("beneficio").ValueKind);

        Assert.Equal(HttpStatusCode.OK, respostaInexistente.StatusCode);
        var corpoInexistente = await respostaInexistente.Content.ReadFromJsonAsync<JsonElement>();
        Assert.False(corpoInexistente.GetProperty("aprovado").GetBoolean());
        Assert.Equal(JsonValueKind.Null, corpoInexistente.GetProperty("beneficio").ValueKind);
        Assert.Contains(corpoInexistente.GetProperty("motivos").EnumerateArray(),
            m => m.GetProperty("codigo").GetString() == "VOUCHER_INVALIDO");
    }

    [Fact]
    public async Task Rejeita_pela_restricao_de_valor_minimo_da_campanha()
    {
        var cenario = await SemearAsync();
        var codigo = $"MIN-{Guid.NewGuid():N}";
        await SemearVoucherAsync(cenario, codigo);
        await factory.ExecutarNoBancoAsync(async db =>
        {
            db.RestricoesCampanha.Add(new RestricaoCampanha
            {
                Id = Guid.NewGuid(),
                CampanhaId = cenario.CampanhaId,
                ValorMinimo = 300m
            });
            await db.SaveChangesAsync();
        });
        var http = factory.CriarClienteAutenticado("Administrador");

        var resposta = await http.PostAsJsonAsync(Rota, Pedido(cenario, codigo, 200m));

        Assert.Equal(HttpStatusCode.OK, resposta.StatusCode);
        var corpo = await resposta.Content.ReadFromJsonAsync<JsonElement>();
        Assert.False(corpo.GetProperty("aprovado").GetBoolean());
        Assert.Contains(corpo.GetProperty("motivos").EnumerateArray(),
            m => m.GetProperty("codigo").GetString() == "VALOR_MINIMO_NAO_ATENDIDO");
    }

    [Fact]
    public async Task Rejeita_canal_nao_permitido_pela_campanha()
    {
        var cenario = await SemearAsync();
        var codigo = $"CANAL-{Guid.NewGuid():N}";
        await SemearVoucherAsync(cenario, codigo);
        var outroCanalId = Guid.NewGuid();
        await factory.ExecutarNoBancoAsync(async db =>
        {
            db.Canais.Add(new Canal
            {
                Id = outroCanalId,
                Nome = "Site",
                Status = "Ativo",
                CreatedAt = DateTime.UtcNow
            });
            await db.SaveChangesAsync();
        });
        var http = factory.CriarClienteAutenticado("Administrador");

        var resposta = await http.PostAsJsonAsync(Rota, Pedido(cenario, codigo, canalId: outroCanalId));

        Assert.Equal(HttpStatusCode.OK, resposta.StatusCode);
        var corpo = await resposta.Content.ReadFromJsonAsync<JsonElement>();
        Assert.False(corpo.GetProperty("aprovado").GetBoolean());
        Assert.Contains(corpo.GetProperty("motivos").EnumerateArray(),
            m => m.GetProperty("codigo").GetString() == "CANAL_NAO_PERMITIDO");
    }

    [Fact]
    public async Task Rejeita_quando_a_compra_nao_cumpre_as_regras_da_campanha()
    {
        var cenario = await SemearAsync(valorMinimoDaRegra: 1000m);
        var codigo = $"REGRA-{Guid.NewGuid():N}";
        await SemearVoucherAsync(cenario, codigo);
        var http = factory.CriarClienteAutenticado("Administrador");

        var resposta = await http.PostAsJsonAsync(Rota, Pedido(cenario, codigo, 200m));

        Assert.Equal(HttpStatusCode.OK, resposta.StatusCode);
        var corpo = await resposta.Content.ReadFromJsonAsync<JsonElement>();
        Assert.False(corpo.GetProperty("aprovado").GetBoolean());
        Assert.Contains(corpo.GetProperty("motivos").EnumerateArray(),
            m => m.GetProperty("codigo").GetString() == "REGRAS_NAO_ATENDIDAS");
    }

    [Fact]
    public async Task Aceita_o_codigo_no_campo_codigo_alternativo()
    {
        var cenario = await SemearAsync();
        var codigo = $"CODIGO-{Guid.NewGuid():N}";
        await SemearVoucherAsync(cenario, codigo);
        var http = factory.CriarClienteAutenticado("Administrador");

        var resposta = await http.PostAsJsonAsync(Rota, new
        {
            clienteId = cenario.ClienteId,
            lojaId = cenario.LojaId,
            canalId = cenario.CanalId,
            codigo,
            valorTotal = 200m
        });

        Assert.Equal(HttpStatusCode.OK, resposta.StatusCode);
        var corpo = await resposta.Content.ReadFromJsonAsync<JsonElement>();
        Assert.True(corpo.GetProperty("aprovado").GetBoolean());
    }

    [Fact]
    public async Task Payload_sem_codigo_retorna_400_apontando_o_campo()
    {
        var cenario = await SemearAsync();
        var http = factory.CriarClienteAutenticado("Administrador");

        var resposta = await http.PostAsJsonAsync(Rota, new
        {
            clienteId = cenario.ClienteId,
            lojaId = cenario.LojaId,
            canalId = cenario.CanalId,
            valorTotal = 200m
        });

        Assert.Equal(HttpStatusCode.BadRequest, resposta.StatusCode);
        var erro = Assert.Single(await RespostaErro.LerErrosAsync(resposta));
        Assert.Equal("CODIGO_VOUCHER_OBRIGATORIO", erro.Codigo());
        Assert.Equal("codigoVoucher", erro.Campo());
    }

    [Fact]
    public async Task Contexto_inexistente_retorna_404()
    {
        var cenario = await SemearAsync();
        var codigo = $"CTX-{Guid.NewGuid():N}";
        await SemearVoucherAsync(cenario, codigo);
        var http = factory.CriarClienteAutenticado("Administrador");

        var resposta = await http.PostAsJsonAsync(Rota, new
        {
            clienteId = Guid.NewGuid(),
            lojaId = cenario.LojaId,
            canalId = cenario.CanalId,
            codigoVoucher = codigo,
            valorTotal = 200m
        });

        Assert.Equal(HttpStatusCode.NotFound, resposta.StatusCode);
        Assert.Equal("CLIENTE_NAO_ENCONTRADO",
            Assert.Single(await RespostaErro.LerErrosAsync(resposta)).Codigo());
    }

    [Fact]
    public async Task Sem_autenticacao_retorna_401()
    {
        var resposta = await factory.CreateClient().PostAsJsonAsync(Rota, new { });

        Assert.Equal(HttpStatusCode.Unauthorized, resposta.StatusCode);
    }

    [Fact]
    public async Task Chave_de_API_do_sistema_de_vendas_valida_voucher()
    {
        var cenario = await SemearAsync();
        var codigo = $"API-{Guid.NewGuid():N}";
        await SemearVoucherAsync(cenario, codigo);
        var chave = await SemearChaveApiAsync();
        var http = factory.CreateClient();
        http.DefaultRequestHeaders.Add(ApiKeyAuthenticationHandler.Cabecalho, chave);

        var resposta = await http.PostAsJsonAsync(Rota, Pedido(cenario, codigo));

        Assert.Equal(HttpStatusCode.OK, resposta.StatusCode);
        var corpo = await resposta.Content.ReadFromJsonAsync<JsonElement>();
        Assert.True(corpo.GetProperty("aprovado").GetBoolean());

        await factory.ExecutarNoBancoAsync(async db =>
        {
            var voucher = await db.Vouchers.AsNoTracking().SingleAsync(v => v.Codigo == codigo);
            Assert.Equal(StatusVoucher.Disponivel, voucher.Status);
            Assert.Null(voucher.DataUtilizacao);
        });
    }

    private async Task<string> SemearChaveApiAsync()
    {
        var chave = $"chave-teste-{Guid.NewGuid():N}-{Guid.NewGuid():N}";
        await factory.ExecutarNoBancoAsync(async db =>
        {
            db.ChavesApi.Add(new ChaveApi
            {
                Id = Guid.NewGuid(),
                Nome = "Sistema de vendas",
                Hash = ChaveApiHasher.Hash(chave),
                Ativo = true,
                CreatedAt = DateTime.UtcNow
            });
            await db.SaveChangesAsync();
        });
        return chave;
    }
}
