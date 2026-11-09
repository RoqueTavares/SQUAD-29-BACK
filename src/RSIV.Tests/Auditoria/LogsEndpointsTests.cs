using System.Net.Http.Json;
using System.Text.Json;
using RSIV.Domain.Comum;
using RSIV.Tests.Infra;

namespace RSIV.Tests.Auditoria;

public class LogsEndpointsTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    [Fact]
    public async Task Log_devolve_o_nome_do_usuario_e_nulo_quando_nao_ha_usuario()
    {
        var usuarioId = Guid.NewGuid();
        var http = factory.CriarClienteAutenticado("Administrador", usuarioId);
        var entidadeId = Guid.NewGuid();
        var semUsuarioId = Guid.NewGuid();

        await factory.ExecutarNoBancoAsync(async db =>
        {
            db.LogsOperacao.Add(new LogOperacao
            {
                Id = Guid.NewGuid(), UsuarioId = usuarioId, Operacao = OperacaoLog.VoucherCancelado,
                Entidade = "Voucher", EntidadeId = entidadeId, DataOperacao = DateTime.UtcNow
            });
            db.LogsOperacao.Add(new LogOperacao
            {
                Id = Guid.NewGuid(), UsuarioId = null, Operacao = OperacaoLog.VoucherExpirado,
                Entidade = "Voucher", EntidadeId = semUsuarioId, DataOperacao = DateTime.UtcNow
            });
            await db.SaveChangesAsync();
        });

        var resposta = await http.GetFromJsonAsync<JsonElement>("/api/v1/logs?entidade=Voucher&pageSize=100");
        var itens = resposta.GetProperty("items").EnumerateArray().ToList();

        var comUsuario = itens.Single(i => i.GetProperty("entidadeId").GetGuid() == entidadeId);
        Assert.Equal(usuarioId, comUsuario.GetProperty("usuarioId").GetGuid());
        Assert.Equal("Teste Administrador", comUsuario.GetProperty("usuarioNome").GetString());

        var semUsuario = itens.Single(i => i.GetProperty("entidadeId").GetGuid() == semUsuarioId);
        Assert.Equal(JsonValueKind.Null, semUsuario.GetProperty("usuarioNome").ValueKind);
    }
}
