using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using RSIV.Domain.Campanhas;
using RSIV.Tests.Infra;
using RSIV.Tests.Vendas;

namespace RSIV.Tests.Vouchers;

public class VoucherHistoricoEndpointsTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    [Fact]
    public async Task Historico_lista_as_mudancas_em_ordem_cronologica_com_o_nome_de_quem_alterou()
    {
        var codigo = $"HIST-{Guid.NewGuid():N}"[..16];
        var usuarioId = Guid.NewGuid();
        var http = factory.CriarClienteAutenticado("Administrador", usuarioId);

        await factory.ExecutarNoBancoAsync(async db =>
        {
            var cenario = await CenarioVendas.SemearAsync(db);
            var voucherId = await CenarioVendas.SemearVoucherAsync(db, cenario, codigo);
            var agora = DateTime.UtcNow;
            // Inseridos fora de ordem de propósito: a API devolve da mais antiga para a mais recente.
            db.VouchersHistorico.Add(new VoucherHistorico
            {
                Id = Guid.NewGuid(), VoucherId = voucherId, UsuarioId = usuarioId,
                StatusAnterior = StatusVoucher.Disponivel, StatusNovo = StatusVoucher.Utilizado,
                DataAlteracao = agora.AddMinutes(-1), Observacao = "Resgatado."
            });
            db.VouchersHistorico.Add(new VoucherHistorico
            {
                Id = Guid.NewGuid(), VoucherId = voucherId, UsuarioId = null,
                StatusAnterior = null, StatusNovo = StatusVoucher.Disponivel,
                DataAlteracao = agora.AddMinutes(-5), Observacao = "Gerado automaticamente."
            });
            await db.SaveChangesAsync();
        });

        var itens = (await http.GetFromJsonAsync<JsonElement>($"/api/v1/vouchers/{codigo}/historico"))
            .EnumerateArray().ToList();

        Assert.Equal(2, itens.Count);
        Assert.Equal(StatusVoucher.Disponivel, itens[0].GetProperty("statusNovo").GetString());
        Assert.Equal(JsonValueKind.Null, itens[0].GetProperty("usuarioNome").ValueKind);
        Assert.Equal(StatusVoucher.Disponivel, itens[1].GetProperty("statusAnterior").GetString());
        Assert.Equal(StatusVoucher.Utilizado, itens[1].GetProperty("statusNovo").GetString());
        Assert.Equal(usuarioId, itens[1].GetProperty("usuarioId").GetGuid());
        Assert.Equal("Teste Administrador", itens[1].GetProperty("usuarioNome").GetString());
    }

    [Fact]
    public async Task Voucher_sem_mudancas_devolve_lista_vazia()
    {
        var codigo = $"VAZIO-{Guid.NewGuid():N}"[..16];
        await factory.ExecutarNoBancoAsync(async db =>
        {
            var cenario = await CenarioVendas.SemearAsync(db);
            await CenarioVendas.SemearVoucherAsync(db, cenario, codigo);
        });
        var http = factory.CriarClienteAutenticado("Gestor");

        var itens = await http.GetFromJsonAsync<JsonElement>($"/api/v1/vouchers/{codigo}/historico");

        Assert.Empty(itens.EnumerateArray());
    }

    [Fact]
    public async Task Codigo_inexistente_retorna_404()
    {
        var http = factory.CriarClienteAutenticado("Administrador");

        var resposta = await http.GetAsync("/api/v1/vouchers/NAO-EXISTE/historico");

        Assert.Equal(HttpStatusCode.NotFound, resposta.StatusCode);
        Assert.Equal("VOUCHER_NAO_ENCONTRADO", Assert.Single(await RespostaErro.LerErrosAsync(resposta)).Codigo());
    }

    [Fact]
    public async Task Exige_permissao_vouchers_ver()
    {
        var http = factory.CriarClienteAutenticado("Aplicacao");

        var resposta = await http.GetAsync("/api/v1/vouchers/QUALQUER/historico");

        Assert.Equal(HttpStatusCode.Forbidden, resposta.StatusCode);
    }

    [Fact]
    public async Task Sem_autenticacao_retorna_401()
    {
        var resposta = await factory.CreateClient().GetAsync("/api/v1/vouchers/QUALQUER/historico");

        Assert.Equal(HttpStatusCode.Unauthorized, resposta.StatusCode);
    }
}
