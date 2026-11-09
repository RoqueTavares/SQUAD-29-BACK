using Microsoft.EntityFrameworkCore;
using RSIV.Application.Campanhas.DTOs;
using RSIV.Domain.Campanhas;
using RSIV.Domain.Comum;
using RSIV.Domain.Enums;
using RSIV.Domain.Exceptions;
using RSIV.Infrastructure.Data;
using RSIV.Infrastructure.Services;

namespace RSIV.Tests.Campanhas;

public class CampanhaCriacaoTests : IDisposable
{
    private readonly AppDbContext _db;
    private readonly CampanhaService _service;
    private readonly Guid _grupoId = Guid.NewGuid();
    private readonly Guid _tipoPercentualId = Guid.NewGuid();
    private readonly Guid _usuarioId = Guid.NewGuid();

    public CampanhaCriacaoTests()
    {
        _db = new AppDbContext(new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options);
        _service = new CampanhaService(_db);

        _db.GruposLojas.Add(new GrupoLojas { Id = _grupoId, Nome = "Grupo", CreatedAt = DateTime.UtcNow });
        _db.TiposBeneficio.Add(new TipoBeneficio
        {
            Id = _tipoPercentualId, Codigo = "PCT", Nome = "Percentual",
            UnidadeValor = CalculadoraDesconto.Percentual, Ativo = true, CreatedAt = DateTime.UtcNow
        });
        _db.Usuarios.Add(new Usuario
        {
            Id = _usuarioId, Nome = "Admin", Email = "admin@teste.local", SenhaHash = "x",
            Perfil = PerfilUsuario.Administrador.ToString(), CreatedAt = DateTime.UtcNow
        });
        _db.SaveChanges();
    }

    [Fact]
    public async Task Criar_com_solicitante_abre_solicitacao_aguardando_analise()
    {
        var campanha = await _service.CriarAsync(Nova(), _usuarioId);

        var solicitacao = await _db.SolicitacoesPublicacao.SingleAsync(s => s.CampanhaId == campanha.Id);
        Assert.Equal(_usuarioId, solicitacao.SolicitanteId);
        Assert.Equal(StatusCampanha.AguardandoAnalise, solicitacao.Status);
    }

    [Fact]
    public async Task Criar_rejeita_periodo_com_fim_antes_do_inicio()
    {
        var request = Nova() with { DataInicio = DateTime.UtcNow.Date.AddDays(10), DataFim = DateTime.UtcNow.Date };

        var erro = await Assert.ThrowsAsync<ValidacaoException>(() => _service.CriarAsync(request, _usuarioId));

        Assert.Equal("PERIODO_INVALIDO", erro.Erros[0].Codigo);
    }

    [Fact]
    public async Task Criar_rejeita_desconto_percentual_acima_de_100()
    {
        var erro = await Assert.ThrowsAsync<ValidacaoException>(
            () => _service.CriarAsync(Nova() with { ValorBeneficio = 150m }, _usuarioId));

        Assert.Equal("VALOR_BENEFICIO_INVALIDO", erro.Erros[0].Codigo);
    }

    [Fact]
    public async Task Criar_rejeita_tipo_de_beneficio_inexistente()
    {
        var erro = await Assert.ThrowsAsync<ValidacaoException>(
            () => _service.CriarAsync(Nova() with { TipoBeneficioId = Guid.NewGuid() }, _usuarioId));

        Assert.Equal("TIPO_BENEFICIO_NAO_ENCONTRADO", erro.Erros[0].Codigo);
    }

    [Fact]
    public async Task Criar_rejeita_canal_inexistente()
    {
        var erro = await Assert.ThrowsAsync<ValidacaoException>(
            () => _service.CriarAsync(Nova() with { CanalIds = [Guid.NewGuid()] }, _usuarioId));

        Assert.Equal("CANAL_NAO_ENCONTRADO", erro.Erros[0].Codigo);
    }

    [Fact]
    public async Task Criar_rejeita_nome_em_branco()
    {
        var erro = await Assert.ThrowsAsync<ValidacaoException>(
            () => _service.CriarAsync(Nova() with { Nome = "   " }, _usuarioId));

        Assert.Equal("NOME_OBRIGATORIO", erro.Erros[0].Codigo);
    }

    [Fact]
    public async Task Excluir_remove_a_solicitacao_junto_com_a_campanha()
    {
        var campanha = await _service.CriarAsync(Nova(), _usuarioId);

        Assert.True(await _service.ExcluirAsync(campanha.Id));

        Assert.Empty(_db.SolicitacoesPublicacao);
        Assert.Empty(_db.Campanhas);
    }

    [Fact]
    public async Task Atualizar_rejeita_periodo_invertido()
    {
        var campanha = await _service.CriarAsync(Nova(), _usuarioId);

        var erro = await Assert.ThrowsAsync<ValidacaoException>(() => _service.AtualizarAsync(
            campanha.Id,
            new AtualizarCampanhaRequest(null, DateTime.UtcNow.Date.AddDays(60), null, null, null, null, null)));

        Assert.Equal("PERIODO_INVALIDO", erro.Erros[0].Codigo);
    }

    private CriarCampanhaRequest Nova() => new(
        "Campanha de teste",
        DateTime.UtcNow.Date,
        DateTime.UtcNow.Date.AddDays(30),
        _grupoId,
        _tipoPercentualId,
        [],
        [],
        10m);

    public void Dispose() => _db.Dispose();
}
