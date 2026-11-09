using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using RSIV.Infrastructure.Seed;
using RSIV.Tests.Infra;
using Xunit.Abstractions;

namespace RSIV.Tests.PontaAPonta;

// Q12 — teste ponta a ponta. Tudo passa pela API (HTTP), sem ler nem gravar no banco: é o critério
// "fluxo roda sem intervenção no banco". O passo a passo é escrito na saída do teste e o resultado
// da execução fica registrado em docs/testes/Q12-PONTA-A-PONTA.md.
public class FluxoPontaAPontaTests(ApiFactory factory, ITestOutputHelper saida) : IClassFixture<ApiFactory>
{
    private const string Bloqueio =
        "Bloqueado — ver docs/testes/Q12-PONTA-A-PONTA.md: criar a campanha não gera Solicitação de " +
        "Publicação (o Gestor não tem o que aprovar) e não existem GET /api/v1/campanhas/{id}/desempenho " +
        "nem GET /api/v1/logs-operacoes. Remover o Skip quando o backend tiver os três.";

    [Fact(Skip = Bloqueio)]
    public async Task Admin_solicita_gestor_aprova_cliente_compra_voucher_gerado_e_usado_admin_ve_desempenho_e_historico()
    {
        var admin = factory.CriarClienteAutenticado("Administrador");
        var gestor = factory.CriarClienteAutenticado("Gestor");
        var hoje = DateTime.UtcNow.Date;

        Passo("0. Cadastros pela API: tipo de benefício, tipo de regra, grupo, loja, canal e cliente");
        var tipoBeneficioId = await CriarAsync(admin, "/api/v1/tipos-beneficio",
            new { codigo = "Q12_PERCENTUAL", nome = "Desconto percentual", unidadeValor = "PERCENTUAL" });
        await CriarAsync(admin, "/api/v1/tipos-regra", new { codigo = "VALOR_MINIMO", nome = "Valor mínimo" });
        var grupoId = await CriarAsync(admin, "/api/v1/grupos-lojas", new { nome = "Grupo Q12" });
        var lojaId = await CriarAsync(admin, "/api/v1/lojas", new { grupoId, nome = "Loja Q12", status = "Ativo" });
        var canalId = await CriarAsync(admin, "/api/v1/canais", new { nome = "App Q12", status = "Ativo" });
        var clienteId = await CriarAsync(admin, "/clientes", new { cpf = "52998224725", nome = "Cliente Q12" });

        Passo("1. Administrador cria a campanha (10% acima de R$ 100) e pede a publicação");
        var campanhaId = await CriarAsync(admin, "/api/v1/campanhas", new
        {
            nome = "Q12 — 10% acima de R$ 100",
            dataInicio = hoje,
            dataFim = hoje.AddDays(30),
            grupoLojasId = grupoId,
            tipoBeneficioId,
            lojaIds = new[] { lojaId },
            canalIds = new[] { canalId },
            valorBeneficio = 10m
        });
        await CriarAsync(admin, $"/campanhas/{campanhaId}/regras", new { tipo = "VALOR_MINIMO", valor = 100m });
        await EnviarAsync(admin.PostAsJsonAsync($"/api/v1/campanhas/{campanhaId}/restricoes", new
        {
            valorMinimo = 100m,
            limiteUsoCliente = 3,
            dataInicioValidade = hoje,
            dataFimValidade = hoje.AddDays(30),
            canais = new[] { canalId }
        }));
        var pendencias = await LerAsync(admin, $"/api/v1/campanhas/{campanhaId}/pendencias");
        Assert.Equal(0, pendencias.GetArrayLength());

        Passo("2. Gestor encontra a solicitação na fila e aprova");
        var fila = Itens(await LerAsync(gestor, "/solicitacoes?pageSize=100"));
        var solicitacao = fila.FirstOrDefault(s => s.GetProperty("campanhaId").GetGuid() == campanhaId);
        Assert.True(solicitacao.ValueKind == JsonValueKind.Object,
            "A campanha criada pelo Administrador não aparece na fila do Gestor (nenhuma Solicitação de Publicação foi criada).");
        await EnviarAsync(gestor.PatchAsync($"/solicitacoes/{solicitacao.GetProperty("id").GetGuid()}/aprovar", null));
        var campanha = await LerAsync(admin, $"/api/v1/campanhas/{campanhaId}");
        Assert.Equal("Ativa", campanha.GetProperty("situacao").GetString());

        Passo("3. Cliente compra R$ 160 (acima do mínimo da campanha)");
        var compra = await RegistrarCompraAsync(admin, clienteId, lojaId, canalId, null, quantidade: 2, valorUnitario: 80m);
        Assert.Equal(160m, compra.GetProperty("valorFinal").GetDecimal());

        Passo("4. O voucher da campanha é gerado para o cliente");
        var voucher = await AguardarVoucherAsync(admin, clienteId, campanhaId);
        var codigo = voucher.GetProperty("codigo").GetString()!;
        Assert.Equal("Disponível", voucher.GetProperty("status").GetString());

        Passo($"5. Cliente usa o voucher {codigo} numa compra de R$ 200");
        var uso = await RegistrarCompraAsync(admin, clienteId, lojaId, canalId, codigo, quantidade: 2, valorUnitario: 100m);
        Assert.True(uso.GetProperty("voucher").GetProperty("aceito").GetBoolean());
        Assert.Equal(20m, uso.GetProperty("desconto").GetDecimal());
        Assert.Equal(180m, uso.GetProperty("valorFinal").GetDecimal());
        var detalhe = await LerAsync(admin, $"/api/v1/vouchers/{codigo}");
        Assert.Equal("Utilizado", detalhe.GetProperty("status").GetString());

        Passo("6a. Administrador vê o desempenho da campanha");
        var desempenho = await LerAsync(admin, $"/api/v1/campanhas/{campanhaId}/desempenho");
        Assert.Equal(1, Numero(desempenho, "vouchersGerados", "vouchers_gerados"));
        Assert.Equal(1, Numero(desempenho, "vouchersUtilizados", "vouchers_utilizados"));
        Assert.Equal(1, Numero(desempenho, "clientesContemplados", "clientes_contemplados"));

        Passo("6b. Administrador vê o histórico de operações, em ordem e com responsável");
        var historico = Itens(await LerAsync(admin, "/api/v1/logs-operacoes"));
        Assert.Contains(historico, h => Texto(h, "entidadeId", "entidade_id") == campanhaId.ToString());
        Assert.Contains(historico, h => Texto(h, "entidadeId", "entidade_id") == voucher.GetProperty("id").GetGuid().ToString());
        Assert.All(historico, h => Assert.False(string.IsNullOrWhiteSpace(Texto(h, "operacao"))));
        var datas = historico.Select(h => DateTime.Parse(Texto(h, "dataOperacao", "data_operacao")!)).ToList();
        Assert.Equal(datas.OrderByDescending(d => d), datas);
        Assert.Equal(HttpStatusCode.Forbidden, (await gestor.GetAsync("/api/v1/logs-operacoes")).StatusCode);
    }

    // ---- passo a passo e chamadas HTTP ----

    private void Passo(string descricao) => saida.WriteLine($"[{DateTime.Now:HH:mm:ss}] {descricao}");

    private async Task<JsonElement> EnviarAsync(Task<HttpResponseMessage> requisicao)
    {
        var resposta = await requisicao;
        var corpo = await resposta.Content.ReadAsStringAsync();
        var rota = $"{resposta.RequestMessage!.Method} {resposta.RequestMessage.RequestUri!.PathAndQuery}";
        saida.WriteLine($"    {rota} -> {(int)resposta.StatusCode}");
        Assert.True(resposta.IsSuccessStatusCode, $"{rota} respondeu {(int)resposta.StatusCode}: {corpo}");
        return string.IsNullOrWhiteSpace(corpo) ? default : JsonDocument.Parse(corpo).RootElement.Clone();
    }

    private Task<JsonElement> LerAsync(HttpClient cliente, string rota) => EnviarAsync(cliente.GetAsync(rota));

    private async Task<Guid> CriarAsync(HttpClient cliente, string rota, object corpo) =>
        (await EnviarAsync(cliente.PostAsJsonAsync(rota, corpo))).GetProperty("id").GetGuid();

    private Task<JsonElement> RegistrarCompraAsync(
        HttpClient cliente, Guid clienteId, Guid lojaId, Guid canalId, string? codigoVoucher,
        int quantidade, decimal valorUnitario, Guid? produtoId = null, Guid? categoriaId = null) =>
        EnviarAsync(cliente.PostAsJsonAsync("/api/v1/transacoes", new
        {
            clienteId,
            vendaId = Guid.NewGuid(),
            lojaId,
            canalId,
            codigoVoucher,
            valorTotal = Math.Round(quantidade * valorUnitario, 2),
            itens = new[]
            {
                new { produtoId = produtoId ?? Guid.NewGuid(), categoriaId, descricao = "Item", quantidade, valorUnitario }
            }
        }));

    // A geração roda em segundo plano (B30); espera aparecer na consulta da API, sem olhar o banco.
    private async Task<JsonElement> AguardarVoucherAsync(HttpClient cliente, Guid clienteId, Guid campanhaId)
    {
        for (var tentativa = 0; tentativa < 50; tentativa++)
        {
            var resposta = await cliente.GetAsync($"/api/v1/clientes/{clienteId}/vouchers?pageSize=50");
            var lista = Itens(JsonDocument.Parse(await resposta.Content.ReadAsStringAsync()).RootElement.Clone());
            var voucher = lista.FirstOrDefault(v => v.GetProperty("campanhaId").GetGuid() == campanhaId);
            if (voucher.ValueKind == JsonValueKind.Object)
            {
                saida.WriteLine($"    voucher {voucher.GetProperty("codigo").GetString()} gerado após {tentativa * 100} ms");
                return voucher;
            }
            await Task.Delay(100);
        }

        Assert.Fail($"Nenhum voucher da campanha {campanhaId} foi gerado para o cliente em 5 s.");
        return default;
    }

    private static List<JsonElement> Itens(JsonElement json) =>
        (json.ValueKind == JsonValueKind.Array ? json : json.GetProperty("items")).EnumerateArray().ToList();

    // O front espera snake_case nestes contratos novos e a API responde em camelCase; aceita os dois.
    private static JsonElement? Propriedade(JsonElement json, params string[] nomes)
    {
        foreach (var nome in nomes)
            if (json.TryGetProperty(nome, out var valor))
                return valor;
        return null;
    }

    private static string? Texto(JsonElement json, params string[] nomes) => Propriedade(json, nomes)?.ToString();

    private static int Numero(JsonElement json, params string[] nomes) =>
        Propriedade(json, nomes)?.GetInt32() ?? throw new KeyNotFoundException(string.Join(" / ", nomes));

    // ---- trecho que já funciona hoje: compra -> voucher gerado -> cliente usa ----

    // As campanhas publicadas vêm do seed de demonstração da própria API (Seed:DadosDemonstracao),
    // não de escrita direta no banco: é a única forma de ter campanha publicada sem o passo 2.
    public class ApiComDadosDemonstracao : ApiFactory
    {
        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            base.ConfigureWebHost(builder);
            builder.UseSetting(DadosDemonstracaoSeeder.ChaveConfiguracao, "true");
        }
    }

    public class TrechoCompraGeracaoEUso(ApiComDadosDemonstracao factory, ITestOutputHelper saida)
        : IClassFixture<ApiComDadosDemonstracao>
    {
        [Fact]
        public async Task Cliente_compra_voucher_e_gerado_e_o_cliente_usa_sem_intervencao_no_banco()
        {
            var roteiro = new FluxoPontaAPontaTests(factory, saida);
            var admin = factory.CriarClienteAutenticado("Administrador");
            var bruno = DadosDemonstracaoSeeder.ClienteBrunoId;
            var loja = DadosDemonstracaoSeeder.LojaCentroId;
            var canal = DadosDemonstracaoSeeder.CanalAppId;
            var cafe = Guid.Parse("a0000000-0000-0000-0000-000000000001");
            var bebidas = Guid.Parse("c0000000-0000-0000-0000-000000000001");

            roteiro.Passo("3. Cliente (Bruno, sem vouchers) compra 1 Café Premium de R$ 32,90");
            var compra = await roteiro.RegistrarCompraAsync(admin, bruno, loja, canal, null, 1, 32.90m, cafe, bebidas);
            Assert.Equal(32.90m, compra.GetProperty("valorFinal").GetDecimal());

            roteiro.Passo("4. A campanha \"R$ 15 no Café Premium\" gera um voucher para o Bruno");
            var voucher = await roteiro.AguardarVoucherAsync(admin, bruno, DadosDemonstracaoSeeder.CampanhaItemId);
            var codigo = voucher.GetProperty("codigo").GetString()!;
            Assert.Equal("Disponível", voucher.GetProperty("status").GetString());

            roteiro.Passo($"5. Bruno usa o voucher {codigo} em outra compra do Café Premium");
            var uso = await roteiro.RegistrarCompraAsync(admin, bruno, loja, canal, codigo, 1, 32.90m, cafe, bebidas);
            Assert.True(uso.GetProperty("voucher").GetProperty("aceito").GetBoolean());
            Assert.Equal(15m, uso.GetProperty("desconto").GetDecimal());
            Assert.Equal(17.90m, uso.GetProperty("valorFinal").GetDecimal());

            var detalhe = await roteiro.LerAsync(admin, $"/api/v1/vouchers/{codigo}");
            Assert.Equal("Utilizado", detalhe.GetProperty("status").GetString());
            Assert.NotEqual(JsonValueKind.Null, detalhe.GetProperty("dataUtilizacao").ValueKind);

            roteiro.Passo("5b. O mesmo voucher não pode ser usado de novo");
            var reuso = await roteiro.RegistrarCompraAsync(admin, bruno, loja, canal, codigo, 1, 32.90m, cafe, bebidas);
            Assert.False(reuso.GetProperty("voucher").GetProperty("aceito").GetBoolean());
            Assert.Contains(reuso.GetProperty("voucher").GetProperty("motivos").EnumerateArray(),
                m => m.GetProperty("codigo").GetString() == "VOUCHER_JA_UTILIZADO");
        }
    }
}
