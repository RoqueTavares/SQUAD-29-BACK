using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using RSIV.Domain.Campanhas;
using RSIV.Domain.Comum;
using RSIV.Domain.Enums;
using RSIV.Tests.Infra;

namespace RSIV.Tests.Solicitacoes;

public class SolicitacoesEndpointsTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    [Fact]
    public async Task Sem_token_retorna_401()
    {
        var resposta = await factory.CreateClient().GetAsync("/api/v1/solicitacoes");

        Assert.Equal(HttpStatusCode.Unauthorized, resposta.StatusCode);
        Assert.Equal("NAO_AUTENTICADO", Assert.Single(await RespostaErro.LerErrosAsync(resposta)).Codigo());
    }

    [Fact]
    public async Task Outro_perfil_recebe_403()
    {
        var client = factory.CriarClienteAutenticado("Cliente");

        var resposta = await client.GetAsync("/api/v1/solicitacoes");

        Assert.Equal(HttpStatusCode.Forbidden, resposta.StatusCode);
        Assert.Equal("ACESSO_NEGADO", Assert.Single(await RespostaErro.LerErrosAsync(resposta)).Codigo());
    }

    [Fact]
    public async Task Gestor_lista_e_detalha_solicitacao_aguardando_analise()
    {
        var adminId = Guid.NewGuid();
        var solicitacaoId = Guid.NewGuid();
        await factory.ExecutarNoBancoAsync(async db =>
        {
            var admin = new Usuario
            {
                Id = adminId,
                Nome = "Ana Souza",
                Email = $"ana-{adminId:N}@rsiv.com",
                SenhaHash = "hash",
                Perfil = "Administrador",
                CreatedAt = DateTime.UtcNow
            };
            var beneficio = new TipoBeneficio { Id = Guid.NewGuid(), Codigo = "DESC", Nome = "Desconto", CreatedAt = DateTime.UtcNow };
            var campanha = new Campanha
            {
                Id = Guid.NewGuid(),
                Nome = "Natal",
                Descricao = "Campanha de natal",
                DataInicio = DateTime.UtcNow,
                DataFim = DateTime.UtcNow.AddDays(10),
                Status = StatusCampanha.AguardandoAnalise,
                TipoBeneficio = beneficio,
                CreatedAt = DateTime.UtcNow
            };
            db.SolicitacoesPublicacao.Add(new SolicitacaoPublicacao
            {
                Id = solicitacaoId,
                Campanha = campanha,
                Solicitante = admin,
                Status = StatusCampanha.AguardandoAnalise,
                DataSolicitacao = DateTime.UtcNow
            });
            await db.SaveChangesAsync();
        });
        var gestor = factory.CriarClienteAutenticado("Gestor");

        var lista = await gestor.GetAsync("/api/v1/solicitacoes");
        Assert.Equal(HttpStatusCode.OK, lista.StatusCode);

        var detalhe = await gestor.GetFromJsonAsync<JsonElement>($"/api/v1/solicitacoes/{solicitacaoId}");
        Assert.Equal("Natal", detalhe.GetProperty("nome").GetString());
        Assert.Equal("Desconto", detalhe.GetProperty("beneficio").GetProperty("nome").GetString());
        Assert.Equal("Ana Souza", detalhe.GetProperty("administrador").GetProperty("nome").GetString());
    }

    [Fact]
    public async Task Administrador_nao_detalha_solicitacao_alheia()
    {
        var solicitacaoId = Guid.NewGuid();
        await factory.ExecutarNoBancoAsync(async db =>
        {
            var dono = new Usuario
            {
                Id = Guid.NewGuid(),
                Nome = "Bruno",
                Email = $"bruno-{Guid.NewGuid():N}@rsiv.com",
                SenhaHash = "hash",
                Perfil = "Administrador",
                CreatedAt = DateTime.UtcNow
            };
            var beneficio = new TipoBeneficio { Id = Guid.NewGuid(), Codigo = "DESC", Nome = "Desconto", CreatedAt = DateTime.UtcNow };
            db.SolicitacoesPublicacao.Add(new SolicitacaoPublicacao
            {
                Id = solicitacaoId,
                Solicitante = dono,
                Status = StatusCampanha.AguardandoAnalise,
                DataSolicitacao = DateTime.UtcNow,
                Campanha = new Campanha
                {
                    Id = Guid.NewGuid(),
                    Nome = "Alheia",
                    DataInicio = DateTime.UtcNow,
                    DataFim = DateTime.UtcNow.AddDays(1),
                    Status = StatusCampanha.AguardandoAnalise,
                    TipoBeneficio = beneficio,
                    CreatedAt = DateTime.UtcNow
                }
            });
            await db.SaveChangesAsync();
        });
        var outroAdmin = factory.CriarClienteAutenticado("Administrador");

        var resposta = await outroAdmin.GetAsync($"/api/v1/solicitacoes/{solicitacaoId}");

        Assert.Equal(HttpStatusCode.NotFound, resposta.StatusCode);
        Assert.Equal("SOLICITACAO_NAO_ENCONTRADA", Assert.Single(await RespostaErro.LerErrosAsync(resposta)).Codigo());
    }
}
