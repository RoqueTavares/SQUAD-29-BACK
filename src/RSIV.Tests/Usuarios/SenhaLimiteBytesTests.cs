using System.Net;
using System.Net.Http.Json;
using RSIV.Tests.Infra;

namespace RSIV.Tests.Usuarios;

public class SenhaLimiteBytesTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    [Fact]
    public async Task Senha_com_mais_de_72_bytes_e_recusada_ao_ser_redefinida()
    {
        var id = Guid.NewGuid();
        var administrador = factory.CriarClienteAutenticado("Administrador", id);
        // 37 caracteres "á" = 74 bytes em UTF-8: passa na validação de caracteres, mas o BCrypt truncaria.
        var novaSenha = new string('á', 37);

        var resposta = await administrador.PostAsJsonAsync($"/api/v1/usuarios/{id}/redefinir-senha", new { novaSenha });

        Assert.Equal(HttpStatusCode.BadRequest, resposta.StatusCode);
        Assert.Equal("SENHA_INVALIDA", Assert.Single(await RespostaErro.LerErrosAsync(resposta)).Codigo());
    }
}
