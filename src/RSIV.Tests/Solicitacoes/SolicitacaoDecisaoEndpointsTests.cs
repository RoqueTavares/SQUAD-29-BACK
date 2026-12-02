using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using RSIV.Domain.Campanhas;
using RSIV.Domain.Comum;
using RSIV.Domain.Enums;
using RSIV.Infrastructure.Data;
using RSIV.Tests.Infra;

namespace RSIV.Tests.Solicitacoes;

public class SolicitacaoDecisaoEndpointsTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    [Fact]
    public async Task Gestor_aprova_solicitacao_completa_e_publica_campanha()
    {
        var gestorId = Guid.NewGuid();
        var solicitacaoId = Guid.NewGuid();
        await factory.ExecutarNoBancoAsync(db => SemearSolicitacaoAsync(db, solicitacaoId, completa: true));
        var gestor = factory.CriarClienteAutenticado("Gestor", gestorId);

        var resposta = await gestor.PatchAsync($"/api/v1/solicitacoes/{solicitacaoId}/aprovar", null);

        Assert.Equal(HttpStatusCode.OK, resposta.StatusCode);
        var detalhe = await resposta.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(StatusCampanha.Aprovada, detalhe.GetProperty("status").GetString());

        await factory.ExecutarNoBancoAsync(async db =>
        {
            var solicitacao = await db.SolicitacoesPublicacao.Include(s => s.Campanha).SingleAsync(s => s.Id == solicitacaoId);
            Assert.Equal(StatusCampanha.Aprovada, solicitacao.Status);
            Assert.Equal(StatusCampanha.Aprovada, solicitacao.Campanha.Status);
            Assert.Equal(gestorId, solicitacao.Campanha.GestorId);
            Assert.NotNull(solicitacao.Campanha.DataDecisao);
            Assert.NotNull(solicitacao.Campanha.DataPublicacao);
        });
    }

    [Fact]
    public async Task Aprovar_com_pendencias_retorna_400_e_nao_grava()
    {
        var solicitacaoId = Guid.NewGuid();
        await factory.ExecutarNoBancoAsync(db => SemearSolicitacaoAsync(db, solicitacaoId, completa: false));
        var gestor = factory.CriarClienteAutenticado("Gestor");

        var resposta = await gestor.PatchAsync($"/api/v1/solicitacoes/{solicitacaoId}/aprovar", null);

        Assert.Equal(HttpStatusCode.BadRequest, resposta.StatusCode);
        var erros = await RespostaErro.LerErrosAsync(resposta);
        Assert.Contains(erros, e => e.Codigo() == "REGRA_OBRIGATORIA" && e.Campo() == "regras");

        await factory.ExecutarNoBancoAsync(async db =>
        {
            var solicitacao = await db.SolicitacoesPublicacao.Include(s => s.Campanha).SingleAsync(s => s.Id == solicitacaoId);
            Assert.Equal(StatusCampanha.AguardandoAnalise, solicitacao.Status);
            Assert.Null(solicitacao.Campanha.DataPublicacao);
        });
    }

    [Fact]
    public async Task Aprovar_com_regra_invalida_retorna_400_e_nao_publica()
    {
        var solicitacaoId = Guid.NewGuid();
        await factory.ExecutarNoBancoAsync(db => SemearSolicitacaoAsync(db, solicitacaoId, completa: true, valorDaRegra: 0));
        var gestor = factory.CriarClienteAutenticado("Gestor");

        var resposta = await gestor.PatchAsync($"/api/v1/solicitacoes/{solicitacaoId}/aprovar", null);

        Assert.Equal(HttpStatusCode.BadRequest, resposta.StatusCode);
        var erro = Assert.Single(await RespostaErro.LerErrosAsync(resposta));
        Assert.Equal("REGRA_INVALIDA", erro.Codigo());
        Assert.Equal("regras[0].valor", erro.Campo());

        await factory.ExecutarNoBancoAsync(async db =>
        {
            var solicitacao = await db.SolicitacoesPublicacao.Include(s => s.Campanha).SingleAsync(s => s.Id == solicitacaoId);
            Assert.Equal(StatusCampanha.AguardandoAnalise, solicitacao.Status);
            Assert.Equal(StatusCampanha.AguardandoAnalise, solicitacao.Campanha.Status);
            Assert.Null(solicitacao.Campanha.DataPublicacao);
        });
    }

    [Fact]
    public async Task Aprovar_solicitacao_ja_decidida_retorna_409()
    {
        var solicitacaoId = Guid.NewGuid();
        await factory.ExecutarNoBancoAsync(db => SemearSolicitacaoAsync(db, solicitacaoId, completa: true, status: StatusCampanha.Rejeitada));
        var gestor = factory.CriarClienteAutenticado("Gestor");

        var resposta = await gestor.PatchAsync($"/api/v1/solicitacoes/{solicitacaoId}/aprovar", null);

        Assert.Equal(HttpStatusCode.Conflict, resposta.StatusCode);
        Assert.Equal("SOLICITACAO_JA_DECIDIDA", Assert.Single(await RespostaErro.LerErrosAsync(resposta)).Codigo());
    }

    [Fact]
    public async Task Solicitante_nao_pode_aprovar_a_propria_solicitacao()
    {
        var gestorId = Guid.NewGuid();
        var solicitacaoId = Guid.NewGuid();
        await factory.ExecutarNoBancoAsync(db => SemearSolicitacaoAsync(db, solicitacaoId, completa: true, solicitanteId: gestorId));
        var gestor = factory.CriarClienteAutenticado("Gestor", gestorId);

        var resposta = await gestor.PatchAsync($"/api/v1/solicitacoes/{solicitacaoId}/aprovar", null);

        Assert.Equal(HttpStatusCode.Forbidden, resposta.StatusCode);
        Assert.Equal("AUTOAPROVACAO_NAO_PERMITIDA", Assert.Single(await RespostaErro.LerErrosAsync(resposta)).Codigo());

        await factory.ExecutarNoBancoAsync(async db =>
        {
            var solicitacao = await db.SolicitacoesPublicacao.Include(s => s.Campanha).SingleAsync(s => s.Id == solicitacaoId);
            Assert.Equal(StatusCampanha.AguardandoAnalise, solicitacao.Status);
            Assert.Null(solicitacao.Campanha.DataPublicacao);
        });
    }

    [Fact]
    public async Task Solicitante_nao_pode_rejeitar_a_propria_solicitacao()
    {
        var gestorId = Guid.NewGuid();
        var solicitacaoId = Guid.NewGuid();
        await factory.ExecutarNoBancoAsync(db => SemearSolicitacaoAsync(db, solicitacaoId, completa: true, solicitanteId: gestorId));
        var gestor = factory.CriarClienteAutenticado("Gestor", gestorId);

        var resposta = await gestor.PatchAsJsonAsync($"/api/v1/solicitacoes/{solicitacaoId}/rejeitar", new { justificativa = "Motivo" });

        Assert.Equal(HttpStatusCode.Forbidden, resposta.StatusCode);
        Assert.Equal("AUTOAPROVACAO_NAO_PERMITIDA", Assert.Single(await RespostaErro.LerErrosAsync(resposta)).Codigo());
    }

    [Fact]
    public async Task Administrador_aprova_solicitacao()
    {
        var solicitacaoId = Guid.NewGuid();
        await factory.ExecutarNoBancoAsync(db => SemearSolicitacaoAsync(db, solicitacaoId, completa: true));
        var administrador = factory.CriarClienteAutenticado("Administrador");

        var resposta = await administrador.PatchAsync($"/api/v1/solicitacoes/{solicitacaoId}/aprovar", null);

        Assert.Equal(HttpStatusCode.OK, resposta.StatusCode);
    }

    [Fact]
    public async Task Rejeitar_sem_justificativa_retorna_400_apontando_o_campo()
    {
        var solicitacaoId = Guid.NewGuid();
        await factory.ExecutarNoBancoAsync(db => SemearSolicitacaoAsync(db, solicitacaoId, completa: true));
        var gestor = factory.CriarClienteAutenticado("Gestor");

        var resposta = await gestor.PatchAsJsonAsync($"/api/v1/solicitacoes/{solicitacaoId}/rejeitar", new { justificativa = "   " });

        Assert.Equal(HttpStatusCode.BadRequest, resposta.StatusCode);
        var erro = Assert.Single(await RespostaErro.LerErrosAsync(resposta));
        Assert.Equal("JUSTIFICATIVA_OBRIGATORIA", erro.Codigo());
        Assert.Equal("justificativa", erro.Campo());
    }

    [Fact]
    public async Task Rejeitar_grava_justificativa_e_nunca_publica()
    {
        var gestorId = Guid.NewGuid();
        var solicitacaoId = Guid.NewGuid();
        await factory.ExecutarNoBancoAsync(db => SemearSolicitacaoAsync(db, solicitacaoId, completa: true));
        var gestor = factory.CriarClienteAutenticado("Gestor", gestorId);

        var resposta = await gestor.PatchAsJsonAsync($"/api/v1/solicitacoes/{solicitacaoId}/rejeitar", new { justificativa = "Regra fora da política" });

        Assert.Equal(HttpStatusCode.OK, resposta.StatusCode);

        await factory.ExecutarNoBancoAsync(async db =>
        {
            var solicitacao = await db.SolicitacoesPublicacao.Include(s => s.Campanha).SingleAsync(s => s.Id == solicitacaoId);
            Assert.Equal(StatusCampanha.Rejeitada, solicitacao.Status);
            Assert.Equal("Regra fora da política", solicitacao.Campanha.JustificativaRejeicao);
            Assert.Equal(gestorId, solicitacao.Campanha.GestorId);
            Assert.NotNull(solicitacao.Campanha.DataDecisao);
            Assert.Null(solicitacao.Campanha.DataPublicacao);
        });
    }

    [Fact]
    public async Task Rejeitar_solicitacao_ja_decidida_retorna_409()
    {
        var solicitacaoId = Guid.NewGuid();
        await factory.ExecutarNoBancoAsync(db => SemearSolicitacaoAsync(db, solicitacaoId, completa: true, status: StatusCampanha.Aprovada));
        var gestor = factory.CriarClienteAutenticado("Gestor");

        var resposta = await gestor.PatchAsJsonAsync($"/api/v1/solicitacoes/{solicitacaoId}/rejeitar", new { justificativa = "Motivo" });

        Assert.Equal(HttpStatusCode.Conflict, resposta.StatusCode);
        Assert.Equal("SOLICITACAO_JA_DECIDIDA", Assert.Single(await RespostaErro.LerErrosAsync(resposta)).Codigo());
    }

    private static async Task SemearSolicitacaoAsync(
        AppDbContext db,
        Guid solicitacaoId,
        bool completa,
        string status = StatusCampanha.AguardandoAnalise,
        decimal valorDaRegra = 10,
        Guid? solicitanteId = null)
    {
        var agora = DateTime.UtcNow;
        var solicitante = new Usuario
        {
            Id = solicitanteId ?? Guid.NewGuid(),
            Nome = "Ana Souza",
            Email = $"ana-{Guid.NewGuid():N}@rsiv.com",
            SenhaHash = "hash",
            Perfil = "Administrador",
            CreatedAt = agora
        };
        var beneficio = new TipoBeneficio { Id = Guid.NewGuid(), Codigo = "DESC", Nome = "Desconto", CreatedAt = agora };
        var campanha = new Campanha
        {
            Id = Guid.NewGuid(),
            Nome = "Natal",
            DataInicio = agora,
            DataFim = agora.AddDays(10),
            Status = status,
            TipoBeneficio = beneficio,
            CreatedAt = agora
        };

        if (completa)
        {
            var tipoRegra = new TipoRegra { Id = Guid.NewGuid(), Codigo = TipoRegraCodigo.ValorMinimo, Nome = "Valor mínimo", CreatedAt = agora };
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
                TipoRegra = tipoRegra,
                Valor = valorDaRegra,
                CreatedAt = agora
            });
        }

        db.SolicitacoesPublicacao.Add(new SolicitacaoPublicacao
        {
            Id = solicitacaoId,
            Campanha = campanha,
            Solicitante = solicitante,
            Status = status,
            DataSolicitacao = agora
        });
        await db.SaveChangesAsync();
    }
}
