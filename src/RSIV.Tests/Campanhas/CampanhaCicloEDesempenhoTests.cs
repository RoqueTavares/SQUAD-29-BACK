using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using RSIV.Domain.Campanhas;
using RSIV.Domain.Comum;
using RSIV.Domain.Enums;
using RSIV.Domain.Exceptions;
using RSIV.Domain.Vendas;
using RSIV.Infrastructure.Data;
using RSIV.Infrastructure.Services;
using RSIV.Tests.Infra;
using RSIV.Tests.Vendas;

namespace RSIV.Tests.Campanhas;

public class CampanhaInativarReenviarTests : IDisposable
{
    private readonly AppDbContext _db = CenarioVendas.NovoBanco();
    private readonly CampanhaService _service;
    private readonly Guid _usuarioId = Guid.NewGuid();

    public CampanhaInativarReenviarTests()
    {
        _service = new CampanhaService(_db, new CampanhaPublicacaoValidator(_db));
        _db.Usuarios.Add(new Usuario
        {
            Id = _usuarioId, Nome = "Gestor", Email = "g@teste.local", SenhaHash = "x",
            Perfil = PerfilUsuario.Gestor.ToString(), CreatedAt = DateTime.UtcNow
        });
        _db.SaveChanges();
    }

    public void Dispose() => _db.Dispose();

    // Campanha com restrição completa e uma regra válida, pronta para ser (re)enviada.
    private async Task<Guid> SemearRejeitadaAsync(bool completa = true)
    {
        var cenario = await CenarioVendas.SemearAsync(_db, publicada: false);
        var campanha = await _db.Campanhas.SingleAsync(c => c.Id == cenario.CampanhaId);
        campanha.Status = StatusCampanha.Rejeitada;
        campanha.JustificativaRejeicao = "Ajustar valor.";
        campanha.DataDecisao = DateTime.UtcNow.AddDays(-1);
        campanha.GestorId = _usuarioId;

        if (completa)
        {
            _db.RestricoesCampanha.Add(new RestricaoCampanha
            {
                Id = Guid.NewGuid(), CampanhaId = campanha.Id, ValorMinimo = 50m, LimiteUsoCliente = 1,
                DataInicioValidade = DateTime.UtcNow.Date, DataFimValidade = DateTime.UtcNow.Date.AddDays(30)
            });
            _db.CampanhasRegras.Add(CenarioVendas.RegraValorMinimo(campanha.Id, 50m));
        }

        await _db.SaveChangesAsync();
        return campanha.Id;
    }

    [Theory]
    [InlineData(StatusCampanha.Aprovada)]
    [InlineData(StatusCampanha.Ativa)]
    public async Task Inativar_campanha_publicada_muda_o_status(string statusInicial)
    {
        var cenario = await CenarioVendas.SemearAsync(_db);
        (await _db.Campanhas.SingleAsync(c => c.Id == cenario.CampanhaId)).Status = statusInicial;
        await _db.SaveChangesAsync();

        var resposta = await _service.InativarAsync(cenario.CampanhaId);

        Assert.Equal(StatusCampanha.Inativa, resposta!.Status);
        Assert.Equal(SituacaoCampanha.Inativa, resposta.Situacao);
    }

    [Fact]
    public async Task Inativar_nao_apaga_nem_altera_vouchers_existentes()
    {
        var cenario = await CenarioVendas.SemearAsync(_db);
        await CenarioVendas.SemearVoucherAsync(_db, cenario, "V-MANTIDO");

        await _service.InativarAsync(cenario.CampanhaId);

        Assert.Equal(StatusVoucher.Disponivel, (await _db.Vouchers.SingleAsync(v => v.Codigo == "V-MANTIDO")).Status);
    }

    [Fact]
    public async Task Inativar_campanha_ja_inativa_retorna_conflito()
    {
        var cenario = await CenarioVendas.SemearAsync(_db);
        await _service.InativarAsync(cenario.CampanhaId);

        var erro = await Assert.ThrowsAsync<ConflitoException>(() => _service.InativarAsync(cenario.CampanhaId));

        Assert.Equal("CAMPANHA_JA_INATIVA", erro.Erros[0].Codigo);
    }

    [Fact]
    public async Task Inativar_campanha_nao_publicada_retorna_conflito()
    {
        var cenario = await CenarioVendas.SemearAsync(_db, publicada: false);

        var erro = await Assert.ThrowsAsync<ConflitoException>(() => _service.InativarAsync(cenario.CampanhaId));

        Assert.Equal("CAMPANHA_NAO_PUBLICADA", erro.Erros[0].Codigo);
    }

    [Fact]
    public async Task Inativar_campanha_inexistente_retorna_nulo()
    {
        Assert.Null(await _service.InativarAsync(Guid.NewGuid()));
    }

    [Fact]
    public async Task Reenviar_rejeitada_volta_para_analise_com_nova_solicitacao_e_limpa_a_rejeicao()
    {
        var id = await SemearRejeitadaAsync();

        var resposta = await _service.ReenviarAsync(id, _usuarioId);

        Assert.Equal(StatusCampanha.AguardandoAnalise, resposta!.Status);
        var campanha = await _db.Campanhas.SingleAsync(c => c.Id == id);
        Assert.Null(campanha.JustificativaRejeicao);
        Assert.Null(campanha.DataDecisao);
        Assert.Null(campanha.GestorId);
        var solicitacao = await _db.SolicitacoesPublicacao.SingleAsync(s => s.CampanhaId == id);
        Assert.Equal(StatusCampanha.AguardandoAnalise, solicitacao.Status);
        Assert.Equal(_usuarioId, solicitacao.SolicitanteId);
    }

    [Fact]
    public async Task Reenviar_mantem_o_historico_de_solicitacoes_anteriores()
    {
        var id = await SemearRejeitadaAsync();
        _db.SolicitacoesPublicacao.Add(new SolicitacaoPublicacao
        {
            Id = Guid.NewGuid(), CampanhaId = id, SolicitanteId = _usuarioId,
            Status = StatusCampanha.Rejeitada, DataSolicitacao = DateTime.UtcNow.AddDays(-2)
        });
        await _db.SaveChangesAsync();

        await _service.ReenviarAsync(id, _usuarioId);

        Assert.Equal(2, await _db.SolicitacoesPublicacao.CountAsync(s => s.CampanhaId == id));
    }

    [Fact]
    public async Task Reenviar_com_pendencias_de_publicacao_retorna_validacao_e_nao_altera_nada()
    {
        var id = await SemearRejeitadaAsync(completa: false);

        var erro = await Assert.ThrowsAsync<ValidacaoException>(() => _service.ReenviarAsync(id, _usuarioId));

        Assert.Contains(erro.Erros, e => e.Codigo == "REGRA_OBRIGATORIA");
        Assert.Equal(StatusCampanha.Rejeitada, (await _db.Campanhas.SingleAsync(c => c.Id == id)).Status);
        Assert.Empty(_db.SolicitacoesPublicacao);
    }

    [Theory]
    [InlineData(StatusCampanha.Aprovada)]
    [InlineData(StatusCampanha.AguardandoAnalise)]
    [InlineData(StatusCampanha.Inativa)]
    public async Task Reenviar_so_e_permitido_para_campanha_rejeitada(string status)
    {
        var cenario = await CenarioVendas.SemearAsync(_db);
        (await _db.Campanhas.SingleAsync(c => c.Id == cenario.CampanhaId)).Status = status;
        await _db.SaveChangesAsync();

        var erro = await Assert.ThrowsAsync<ConflitoException>(() => _service.ReenviarAsync(cenario.CampanhaId, _usuarioId));

        Assert.Equal("CAMPANHA_NAO_REJEITADA", erro.Erros[0].Codigo);
    }

    [Fact]
    public async Task Reenviar_campanha_inexistente_retorna_nulo()
    {
        Assert.Null(await _service.ReenviarAsync(Guid.NewGuid(), _usuarioId));
    }
}

public class CampanhaDesempenhoResumoTests : IDisposable
{
    private readonly AppDbContext _db = CenarioVendas.NovoBanco();
    private CampanhaDesempenhoService Servico => new(_db);

    public void Dispose() => _db.Dispose();

    [Fact]
    public async Task Sem_vouchers_devolve_zeros()
    {
        await CenarioVendas.SemearAsync(_db);

        var resumo = await Servico.ObterResumoAsync(null, null);

        Assert.Equal(1, resumo.TotalCampanhas);
        Assert.Equal(0, resumo.Gerados);
        Assert.Equal(0m, resumo.TaxaUtilizacao);
        Assert.Equal(0m, resumo.DescontoTotal);
        Assert.Empty(resumo.PorCampanha);
        Assert.Empty(resumo.TopCampanhas);
    }

    [Fact]
    public async Task Conta_vouchers_por_status_com_expirado_derivado_e_calcula_a_taxa()
    {
        var cenario = await CenarioVendas.SemearAsync(_db);
        await CenarioVendas.SemearVoucherAsync(_db, cenario, "D1");
        await CenarioVendas.SemearVoucherAsync(_db, cenario, "U1", StatusVoucher.Utilizado);
        await CenarioVendas.SemearVoucherAsync(_db, cenario, "U2", StatusVoucher.Utilizado);
        await CenarioVendas.SemearVoucherAsync(_db, cenario, "C1", StatusVoucher.Cancelado);
        await CenarioVendas.SemearVoucherAsync(_db, cenario, "E1", validade: DateTime.UtcNow.AddDays(-1));
        await CenarioVendas.SemearVoucherAsync(_db, cenario, "E2", StatusVoucher.Expirado);

        var resumo = await Servico.ObterResumoAsync(null, null);

        Assert.Equal(6, resumo.Gerados);
        Assert.Equal(new DesempenhoPorStatusLocal(1, 2, 2, 1), new DesempenhoPorStatusLocal(
            resumo.PorStatus.Disponivel, resumo.PorStatus.Utilizado, resumo.PorStatus.Expirado, resumo.PorStatus.Cancelado));
        Assert.Equal(2m / 6m, resumo.TaxaUtilizacao);
        Assert.Equal(1, resumo.ClientesContemplados);
        var item = Assert.Single(resumo.PorCampanha);
        Assert.Equal(cenario.CampanhaId, item.CampanhaId);
        Assert.Equal(6, item.Gerados);
        Assert.Equal(2, item.Utilizados);
    }

    private record DesempenhoPorStatusLocal(int Disponivel, int Utilizado, int Expirado, int Cancelado);

    [Fact]
    public async Task Soma_o_desconto_concedido_por_campanha_a_partir_das_compras_com_voucher()
    {
        var cenario = await CenarioVendas.SemearAsync(_db);
        var voucherId = await CenarioVendas.SemearVoucherAsync(_db, cenario, "U1", StatusVoucher.Utilizado);
        await CenarioVendas.SemearVoucherAsync(_db, cenario, "U2", StatusVoucher.Utilizado);
        foreach (var desconto in new[] { 10m, 15.5m })
        {
            var transacaoId = await CenarioVendas.SemearTransacaoAsync(_db, cenario, 100m);
            var transacao = await _db.TransacoesCompra.SingleAsync(t => t.Id == transacaoId);
            transacao.VoucherId = voucherId;
            transacao.ValorDesconto = desconto;
        }
        // Compra sem voucher não conta como desconto concedido.
        await CenarioVendas.SemearTransacaoAsync(_db, cenario, 80m);
        await _db.SaveChangesAsync();

        var resumo = await Servico.ObterResumoAsync(null, null);

        Assert.Equal(25.5m, resumo.DescontoTotal);
        Assert.Equal(25.5m, Assert.Single(resumo.PorCampanha).DescontoTotal);
    }

    [Fact]
    public async Task Ranking_ordena_por_utilizacao_e_limita_o_top_a_cinco()
    {
        var cenario = await CenarioVendas.SemearAsync(_db);
        var ids = new List<Guid> { cenario.CampanhaId };
        for (var i = 0; i < 6; i++)
            ids.Add(await CenarioVendas.SemearCampanhaAdicionalAsync(_db, cenario));

        for (var i = 0; i < ids.Count; i++)
            for (var j = 0; j <= i; j++)
                await CenarioVendas.SemearVoucherAsync(_db, cenario, $"V-{i}-{j}", StatusVoucher.Utilizado, campanhaId: ids[i]);

        var resumo = await Servico.ObterResumoAsync(null, null);

        Assert.Equal(7, resumo.PorCampanha.Count);
        Assert.Equal(5, resumo.TopCampanhas.Count);
        Assert.Equal(ids[6], resumo.TopCampanhas[0].CampanhaId);
        Assert.Equal(resumo.PorCampanha.Select(x => x.Utilizados).OrderByDescending(x => x), resumo.PorCampanha.Select(x => x.Utilizados));
    }

    [Fact]
    public async Task Filtra_pelo_periodo_de_geracao_com_data_final_inclusiva()
    {
        var cenario = await CenarioVendas.SemearAsync(_db);
        var hoje = DateTime.UtcNow.Date;
        await CenarioVendas.SemearVoucherAsync(_db, cenario, "RECENTE");
        var antigo = await CenarioVendas.SemearVoucherAsync(_db, cenario, "ANTIGO");
        (await _db.Vouchers.SingleAsync(v => v.Id == antigo)).DataGeracao = hoje.AddDays(-20).AddHours(12);
        await _db.SaveChangesAsync();

        var recentes = await Servico.ObterResumoAsync(hoje.AddDays(-1), hoje);
        var antigos = await Servico.ObterResumoAsync(hoje.AddDays(-30), hoje.AddDays(-20));

        Assert.Equal(1, recentes.Gerados);
        Assert.Equal(1, antigos.Gerados);
    }

    [Fact]
    public async Task Periodo_invertido_retorna_validacao()
    {
        var hoje = DateTime.UtcNow.Date;

        var erro = await Assert.ThrowsAsync<ValidacaoException>(() => Servico.ObterResumoAsync(hoje, hoje.AddDays(-3)));

        Assert.Equal("PERIODO_INVALIDO", erro.Erros[0].Codigo);
    }
}

public class CampanhaCicloEndpointsTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    private async Task<Guid> SemearPublicadaAsync()
    {
        var id = Guid.Empty;
        await factory.ExecutarNoBancoAsync(async db => id = (await CenarioVendas.SemearAsync(db)).CampanhaId);
        return id;
    }

    [Fact]
    public async Task Gestor_inativa_campanha_publicada()
    {
        var id = await SemearPublicadaAsync();

        var resposta = await factory.CriarClienteAutenticado(nameof(PerfilUsuario.Gestor)).PostAsync($"/api/v1/campanhas/{id}/inativar", null);

        Assert.Equal(HttpStatusCode.OK, resposta.StatusCode);
        var corpo = await resposta.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(StatusCampanha.Inativa, corpo.GetProperty("status").GetString());
        await factory.ExecutarNoBancoAsync(async db =>
            Assert.True(await db.LogsOperacao.AnyAsync(l => l.Operacao == OperacaoLog.CampanhaInativada && l.EntidadeId == id)));
    }

    [Fact]
    public async Task Inativar_duas_vezes_retorna_409()
    {
        var id = await SemearPublicadaAsync();
        var client = factory.CriarClienteAutenticado(nameof(PerfilUsuario.Gestor));
        await client.PostAsync($"/api/v1/campanhas/{id}/inativar", null);

        var resposta = await client.PostAsync($"/api/v1/campanhas/{id}/inativar", null);

        Assert.Equal(HttpStatusCode.Conflict, resposta.StatusCode);
    }

    [Fact]
    public async Task Inativar_e_reenviar_exigem_permissao()
    {
        var id = await SemearPublicadaAsync();
        var cliente = factory.CriarClientePortal(Guid.NewGuid());

        Assert.Equal(HttpStatusCode.Forbidden, (await cliente.PostAsync($"/api/v1/campanhas/{id}/inativar", null)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await cliente.PostAsync($"/api/v1/campanhas/{id}/reenviar", null)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await factory.CreateClient().PostAsync($"/api/v1/campanhas/{id}/inativar", null)).StatusCode);
    }

    [Fact]
    public async Task Reenviar_campanha_nao_rejeitada_retorna_409_e_inexistente_404()
    {
        var id = await SemearPublicadaAsync();
        var gestor = factory.CriarClienteAutenticado(nameof(PerfilUsuario.Gestor));

        Assert.Equal(HttpStatusCode.Conflict, (await gestor.PostAsync($"/api/v1/campanhas/{id}/reenviar", null)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await gestor.PostAsync($"/api/v1/campanhas/{Guid.NewGuid()}/reenviar", null)).StatusCode);
    }

    [Fact]
    public async Task Desempenho_da_campanha_e_resumo_respondem_para_quem_pode_ver_campanhas()
    {
        var id = await SemearPublicadaAsync();
        var gestor = factory.CriarClienteAutenticado(nameof(PerfilUsuario.Gestor));

        var individual = await gestor.GetAsync($"/api/v1/campanhas/{id}/desempenho");
        var resumo = await gestor.GetAsync("/api/v1/campanhas/desempenho-resumo");

        Assert.Equal(HttpStatusCode.OK, individual.StatusCode);
        Assert.Equal(HttpStatusCode.OK, resumo.StatusCode);
        var corpo = await resumo.Content.ReadFromJsonAsync<JsonElement>();
        Assert.True(corpo.TryGetProperty("porStatus", out _));
        Assert.True(corpo.TryGetProperty("topCampanhas", out _));
        Assert.Equal(HttpStatusCode.NotFound, (await gestor.GetAsync($"/api/v1/campanhas/{Guid.NewGuid()}/desempenho")).StatusCode);
    }

    [Fact]
    public async Task Resumo_com_periodo_invertido_retorna_400_e_cliente_nao_acessa()
    {
        var gestor = factory.CriarClienteAutenticado(nameof(PerfilUsuario.Gestor));

        var invertido = await gestor.GetAsync("/api/v1/campanhas/desempenho-resumo?de=2026-05-10&ate=2026-05-01");
        var cliente = await factory.CriarClientePortal(Guid.NewGuid()).GetAsync("/api/v1/campanhas/desempenho-resumo");

        Assert.Equal(HttpStatusCode.BadRequest, invertido.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, cliente.StatusCode);
    }
}
