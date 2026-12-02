using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using RSIV.Api.Seguranca;
using RSIV.Application.Seguranca;
using RSIV.Domain.Campanhas;
using RSIV.Domain.Comum;
using RSIV.Tests.Infra;

namespace RSIV.Tests.Vendas;

public class TransacoesEndpointsTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    private const string Rota = "/api/v1/transacoes";

    private static object Compra(
        Cenario c, string? codigoVoucher, decimal valorUnitario = 100m, int quantidade = 2, Guid? vendaId = null) => new
    {
        clienteId = c.ClienteId,
        vendaId = vendaId ?? Guid.NewGuid(),
        lojaId = c.LojaId,
        canalId = c.CanalId,
        codigoVoucher,
        valorTotal = valorUnitario * quantidade,
        itens = new[]
        {
            new { produtoId = Guid.NewGuid(), categoriaId = (Guid?)null, descricao = "Item", quantidade, valorUnitario }
        }
    };

    private async Task<Cenario> SemearAsync(
        string unidade = "PERCENTUAL", decimal beneficio = 10m, decimal? valorMinimoDaRegra = null)
    {
        Cenario? cenario = null;
        await factory.ExecutarNoBancoAsync(async db => cenario = await CenarioVendas.SemearAsync(
            db, unidade, beneficio, valorMinimoDaRegra));
        return cenario!;
    }

    private Task SemearVoucherAsync(Cenario c, string codigo, string status = StatusVoucher.Disponivel, DateTime? validade = null) =>
        factory.ExecutarNoBancoAsync(db => CenarioVendas.SemearVoucherAsync(db, c, codigo, status, validade));

    [Fact]
    public async Task Compra_sem_voucher_e_gravada_sem_desconto()
    {
        var cenario = await SemearAsync();
        var cliente = factory.CriarClienteAutenticado("Administrador");

        var resposta = await cliente.PostAsJsonAsync(Rota, Compra(cenario, null));

        Assert.Equal(HttpStatusCode.Created, resposta.StatusCode);
        var corpo = await resposta.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(200m, corpo.GetProperty("valorTotal").GetDecimal());
        Assert.Equal(0m, corpo.GetProperty("desconto").GetDecimal());
        Assert.Equal(200m, corpo.GetProperty("valorFinal").GetDecimal());
        Assert.Equal(JsonValueKind.Null, corpo.GetProperty("voucher").ValueKind);
    }

    [Fact]
    public async Task Voucher_aprovado_resgata_aplica_desconto_percentual_e_grava_a_compra()
    {
        var cenario = await SemearAsync("PERCENTUAL", 10m);
        var codigo = $"OK-{Guid.NewGuid():N}";
        await SemearVoucherAsync(cenario, codigo);
        var cliente = factory.CriarClienteAutenticado("Administrador");

        var resposta = await cliente.PostAsJsonAsync(Rota, Compra(cenario, codigo)); // total 200

        Assert.Equal(HttpStatusCode.Created, resposta.StatusCode);
        var corpo = await resposta.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(20m, corpo.GetProperty("desconto").GetDecimal());
        Assert.Equal(180m, corpo.GetProperty("valorFinal").GetDecimal());
        var voucher = corpo.GetProperty("voucher");
        Assert.True(voucher.GetProperty("aceito").GetBoolean());
        Assert.Equal(codigo, voucher.GetProperty("codigo").GetString());

        var transacaoId = corpo.GetProperty("id").GetGuid();
        await factory.ExecutarNoBancoAsync(async db =>
        {
            var v = await db.Vouchers.AsNoTracking().SingleAsync(x => x.Codigo == codigo);
            Assert.Equal(StatusVoucher.Utilizado, v.Status);
            Assert.NotNull(v.DataUtilizacao);
            Assert.Equal(1, await db.VouchersHistorico.CountAsync(h => h.VoucherId == v.Id && h.StatusNovo == StatusVoucher.Utilizado));

            var t = await db.TransacoesCompra.AsNoTracking().SingleAsync(x => x.Id == transacaoId);
            Assert.Equal(v.Id, t.VoucherId);
            Assert.Equal(20m, t.ValorDesconto);
            Assert.Null(t.MotivoRejeicaoVoucher);
        });
    }

    [Fact]
    public async Task Voucher_de_valor_fixo_desconta_o_valor_e_nunca_passa_do_total()
    {
        var fixo = await SemearAsync("MONETARIO", 15m);
        var grande = await SemearAsync("MONETARIO", 5000m);
        var codigoFixo = $"FIXO-{Guid.NewGuid():N}";
        var codigoGrande = $"GRANDE-{Guid.NewGuid():N}";
        await SemearVoucherAsync(fixo, codigoFixo);
        await SemearVoucherAsync(grande, codigoGrande);
        var cliente = factory.CriarClienteAutenticado("Administrador");

        var respFixo = await (await cliente.PostAsJsonAsync(Rota, Compra(fixo, codigoFixo))).Content.ReadFromJsonAsync<JsonElement>();
        var respGrande = await (await cliente.PostAsJsonAsync(Rota, Compra(grande, codigoGrande))).Content.ReadFromJsonAsync<JsonElement>();

        Assert.Equal(15m, respFixo.GetProperty("desconto").GetDecimal());
        Assert.Equal(185m, respFixo.GetProperty("valorFinal").GetDecimal());
        Assert.Equal(200m, respGrande.GetProperty("desconto").GetDecimal());
        Assert.Equal(0m, respGrande.GetProperty("valorFinal").GetDecimal());
    }

    [Fact]
    public async Task Gestor_nao_pode_registrar_compra_nem_gerar_vouchers()
    {
        var cenario = await SemearAsync();
        var cliente = factory.CriarClienteAutenticado("Gestor");

        var resposta = await cliente.PostAsJsonAsync(Rota, Compra(cenario, $"NEG-{Guid.NewGuid():N}"));

        Assert.Equal(HttpStatusCode.Forbidden, resposta.StatusCode);
    }

    [Fact]
    public async Task Voucher_expirado_e_rejeitado_mas_a_compra_e_gravada_com_o_motivo()
    {
        var cenario = await SemearAsync();
        var codigo = $"EXP-{Guid.NewGuid():N}";
        await SemearVoucherAsync(cenario, codigo, validade: DateTime.UtcNow.AddDays(-1));
        var cliente = factory.CriarClienteAutenticado("Administrador");

        var resposta = await cliente.PostAsJsonAsync(Rota, Compra(cenario, codigo));

        Assert.Equal(HttpStatusCode.Created, resposta.StatusCode);
        var corpo = await resposta.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(0m, corpo.GetProperty("desconto").GetDecimal());
        Assert.Equal(corpo.GetProperty("valorTotal").GetDecimal(), corpo.GetProperty("valorFinal").GetDecimal());
        var voucher = corpo.GetProperty("voucher");
        Assert.False(voucher.GetProperty("aceito").GetBoolean());
        Assert.Contains(voucher.GetProperty("motivos").EnumerateArray(), m => m.GetProperty("codigo").GetString() == "VOUCHER_EXPIRADO");

        var transacaoId = corpo.GetProperty("id").GetGuid();
        await factory.ExecutarNoBancoAsync(async db =>
        {
            var t = await db.TransacoesCompra.AsNoTracking().SingleAsync(x => x.Id == transacaoId);
            Assert.Null(t.VoucherId);
            Assert.Equal(0m, t.ValorDesconto);
            Assert.Equal(codigo, t.CodigoVoucherInformado);
            Assert.Contains("VOUCHER_EXPIRADO", t.MotivoRejeicaoVoucher);

            var v = await db.Vouchers.AsNoTracking().SingleAsync(x => x.Codigo == codigo);
            Assert.Equal(StatusVoucher.Disponivel, v.Status);
            Assert.Null(v.DataUtilizacao);
        });
    }

    [Fact]
    public async Task Reuso_do_mesmo_voucher_na_segunda_compra_e_rejeitado()
    {
        var cenario = await SemearAsync();
        var codigo = $"USO-{Guid.NewGuid():N}";
        await SemearVoucherAsync(cenario, codigo);
        var cliente = factory.CriarClienteAutenticado("Administrador");

        var primeira = await cliente.PostAsJsonAsync(Rota, Compra(cenario, codigo));
        var segunda = await cliente.PostAsJsonAsync(Rota, Compra(cenario, codigo));

        Assert.Equal(HttpStatusCode.Created, primeira.StatusCode);
        Assert.Equal(HttpStatusCode.Created, segunda.StatusCode);
        var voucher = (await segunda.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("voucher");
        Assert.False(voucher.GetProperty("aceito").GetBoolean());
        Assert.Contains(voucher.GetProperty("motivos").EnumerateArray(), m => m.GetProperty("codigo").GetString() == "VOUCHER_JA_UTILIZADO");
    }

    [Fact]
    public async Task Compra_que_nao_atinge_a_regra_da_campanha_rejeita_o_voucher()
    {
        var cenario = await SemearAsync(valorMinimoDaRegra: 1000m);
        var codigo = $"REGRA-{Guid.NewGuid():N}";
        await SemearVoucherAsync(cenario, codigo);
        var cliente = factory.CriarClienteAutenticado("Administrador");

        var corpo = await (await cliente.PostAsJsonAsync(Rota, Compra(cenario, codigo))).Content.ReadFromJsonAsync<JsonElement>();

        var voucher = corpo.GetProperty("voucher");
        Assert.False(voucher.GetProperty("aceito").GetBoolean());
        Assert.Contains(voucher.GetProperty("motivos").EnumerateArray(), m => m.GetProperty("codigo").GetString() == "REGRAS_NAO_ATENDIDAS");
        Assert.Equal(0m, corpo.GetProperty("desconto").GetDecimal());
    }

    [Fact]
    public async Task Voucher_de_outro_cliente_e_codigo_inexistente_sao_rejeitados_sem_derrubar_a_compra()
    {
        var cenario = await SemearAsync();
        var codigoAlheio = $"ALHEIO-{Guid.NewGuid():N}";
        await factory.ExecutarNoBancoAsync(db => CenarioVendas.SemearVoucherAsync(db, cenario, codigoAlheio, clienteId: Guid.NewGuid()));
        var cliente = factory.CriarClienteAutenticado("Administrador");

        var alheio = await (await cliente.PostAsJsonAsync(Rota, Compra(cenario, codigoAlheio))).Content.ReadFromJsonAsync<JsonElement>();
        var inexistente = await (await cliente.PostAsJsonAsync(Rota, Compra(cenario, "NAO-EXISTE"))).Content.ReadFromJsonAsync<JsonElement>();

        Assert.Contains(alheio.GetProperty("voucher").GetProperty("motivos").EnumerateArray(),
            m => m.GetProperty("codigo").GetString() == "VOUCHER_DE_OUTRO_CLIENTE");
        Assert.Contains(inexistente.GetProperty("voucher").GetProperty("motivos").EnumerateArray(),
            m => m.GetProperty("codigo").GetString() == "VOUCHER_NAO_ENCONTRADO");
    }

    [Fact]
    public async Task Compra_gerada_cria_vouchers_em_segundo_plano()
    {
        var cenario = await SemearAsync();
        var cliente = factory.CriarClienteAutenticado("Administrador");

        var corpo = await (await cliente.PostAsJsonAsync(Rota, Compra(cenario, null))).Content.ReadFromJsonAsync<JsonElement>();
        var transacaoId = corpo.GetProperty("id").GetGuid();

        var gerado = false;
        for (var tentativa = 0; tentativa < 50 && !gerado; tentativa++)
        {
            await factory.ExecutarNoBancoAsync(async db =>
                gerado = await db.Vouchers.AnyAsync(v => v.TransacaoOrigemId == transacaoId && v.CampanhaId == cenario.CampanhaId));
            if (!gerado) await Task.Delay(100);
        }

        Assert.True(gerado, "O voucher da campanha elegível não foi gerado pelo BackgroundService.");
    }

    [Fact]
    public async Task Requisicao_sem_itens_retorna_400_apontando_o_campo()
    {
        var cenario = await SemearAsync();
        var cliente = factory.CriarClienteAutenticado("Administrador");

        var resposta = await cliente.PostAsJsonAsync(Rota, new
        {
            clienteId = cenario.ClienteId,
            vendaId = Guid.NewGuid(),
            lojaId = cenario.LojaId,
            canalId = cenario.CanalId,
            valorTotal = 0,
            itens = Array.Empty<object>()
        });

        Assert.Equal(HttpStatusCode.BadRequest, resposta.StatusCode);
        var erro = Assert.Single(await RespostaErro.LerErrosAsync(resposta));
        Assert.Equal("ITENS_OBRIGATORIOS", erro.Codigo());
        Assert.Equal("itens", erro.Campo());
    }

    [Fact]
    public async Task Cliente_inexistente_retorna_404()
    {
        var cenario = await SemearAsync();
        var cliente = factory.CriarClienteAutenticado("Administrador");

        var resposta = await cliente.PostAsJsonAsync(Rota, Compra(cenario with { ClienteId = Guid.NewGuid() }, null));

        Assert.Equal(HttpStatusCode.NotFound, resposta.StatusCode);
        Assert.Equal("CLIENTE_NAO_ENCONTRADO", Assert.Single(await RespostaErro.LerErrosAsync(resposta)).Codigo());
    }

    [Fact]
    public async Task Mesma_venda_nao_duplica_e_devolve_a_transacao_gravada()
    {
        var cenario = await SemearAsync();
        var vendaId = Guid.NewGuid();
        var cliente = factory.CriarClienteAutenticado("Administrador");

        var primeira = await cliente.PostAsJsonAsync(Rota, Compra(cenario, null, vendaId: vendaId));
        var segunda = await cliente.PostAsJsonAsync(Rota, Compra(cenario, null, vendaId: vendaId));

        Assert.Equal(HttpStatusCode.Created, primeira.StatusCode);
        Assert.Equal(HttpStatusCode.OK, segunda.StatusCode);

        var primeiraCorpo = await primeira.Content.ReadFromJsonAsync<JsonElement>();
        var segundaCorpo = await segunda.Content.ReadFromJsonAsync<JsonElement>();
        var id = primeiraCorpo.GetProperty("id").GetGuid();
        Assert.Equal(id, segundaCorpo.GetProperty("id").GetGuid());
        Assert.Equal(vendaId, segundaCorpo.GetProperty("vendaId").GetGuid());

        await factory.ExecutarNoBancoAsync(async db =>
        {
            var transacao = await db.TransacoesCompra.SingleAsync(t => t.VendaId == vendaId);
            Assert.Equal(id, transacao.Id);
        });
    }

    [Fact]
    public async Task Get_retorna_a_compra_processada_com_os_itens()
    {
        var cenario = await SemearAsync();
        var vendaId = Guid.NewGuid();
        var cliente = factory.CriarClienteAutenticado("Administrador");
        var criada = await cliente.PostAsJsonAsync(Rota, Compra(cenario, null, vendaId: vendaId));
        var id = (await criada.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();

        var resposta = await cliente.GetAsync($"{Rota}/{id}");

        Assert.Equal(HttpStatusCode.OK, resposta.StatusCode);
        var corpo = await resposta.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(id, corpo.GetProperty("id").GetGuid());
        Assert.Equal(vendaId, corpo.GetProperty("vendaId").GetGuid());
        Assert.Equal(200m, corpo.GetProperty("valorTotal").GetDecimal());
        Assert.Single(corpo.GetProperty("itens").EnumerateArray());
    }

    [Fact]
    public async Task Get_de_transacao_inexistente_retorna_404()
    {
        var resposta = await factory.CriarClienteAutenticado("Administrador")
            .GetAsync($"{Rota}/{Guid.NewGuid()}");

        Assert.Equal(HttpStatusCode.NotFound, resposta.StatusCode);
        Assert.Equal("TRANSACAO_NAO_ENCONTRADA", Assert.Single(await RespostaErro.LerErrosAsync(resposta)).Codigo());
    }

    [Fact]
    public async Task Payload_sem_venda_id_retorna_400()
    {
        var cenario = await SemearAsync();
        var cliente = factory.CriarClienteAutenticado("Administrador");

        var resposta = await cliente.PostAsJsonAsync(Rota, new
        {
            clienteId = cenario.ClienteId,
            lojaId = cenario.LojaId,
            canalId = cenario.CanalId,
            valorTotal = 200m,
            itens = new[] { new { produtoId = Guid.NewGuid(), quantidade = 2, valorUnitario = 100m } }
        });

        Assert.Equal(HttpStatusCode.BadRequest, resposta.StatusCode);
        var erro = Assert.Single(await RespostaErro.LerErrosAsync(resposta));
        Assert.Equal("VENDA_ID_OBRIGATORIO", erro.Codigo());
        Assert.Equal("vendaId", erro.Campo());
    }

    [Fact]
    public async Task Valor_total_divergente_dos_itens_retorna_400()
    {
        var cenario = await SemearAsync();
        var cliente = factory.CriarClienteAutenticado("Administrador");

        var resposta = await cliente.PostAsJsonAsync(Rota, new
        {
            clienteId = cenario.ClienteId,
            vendaId = Guid.NewGuid(),
            lojaId = cenario.LojaId,
            canalId = cenario.CanalId,
            valorTotal = 199m,
            itens = new[] { new { produtoId = Guid.NewGuid(), quantidade = 2, valorUnitario = 100m } }
        });

        Assert.Equal(HttpStatusCode.BadRequest, resposta.StatusCode);
        var erro = Assert.Single(await RespostaErro.LerErrosAsync(resposta));
        Assert.Equal("VALOR_TOTAL_DIVERGENTE", erro.Codigo());
        Assert.Equal("valorTotal", erro.Campo());
    }

    [Fact]
    public async Task Chave_de_API_do_sistema_de_vendas_registra_compra()
    {
        var cenario = await SemearAsync();
        var codigo = $"API-{Guid.NewGuid():N}";
        await SemearVoucherAsync(cenario, codigo);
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
        var cliente = factory.CreateClient();
        cliente.DefaultRequestHeaders.Add(ApiKeyAuthenticationHandler.Cabecalho, chave);

        var resposta = await cliente.PostAsJsonAsync(Rota, Compra(cenario, codigo));

        Assert.Equal(HttpStatusCode.Created, resposta.StatusCode);
        var corpo = await resposta.Content.ReadFromJsonAsync<JsonElement>();
        Assert.True(corpo.GetProperty("voucher").GetProperty("aceito").GetBoolean());

        await factory.ExecutarNoBancoAsync(async db =>
        {
            var voucher = await db.Vouchers.SingleAsync(v => v.Codigo == codigo);
            var historico = await db.VouchersHistorico.SingleAsync(h => h.VoucherId == voucher.Id);
            Assert.Null(historico.UsuarioId);
        });
    }

    [Fact]
    public async Task Sem_autenticacao_retorna_401()
    {
        var resposta = await factory.CreateClient().PostAsJsonAsync(Rota, new { });

        Assert.Equal(HttpStatusCode.Unauthorized, resposta.StatusCode);
    }
}
