using Microsoft.EntityFrameworkCore;
using RSIV.Application.TiposBeneficio.DTOs;
using RSIV.Domain.Campanhas;
using RSIV.Domain.Comum;
using RSIV.Domain.Exceptions;
using RSIV.Infrastructure.Data;
using RSIV.Infrastructure.Services;

namespace RSIV.Tests.TiposBeneficio;

public class TipoBeneficioUnidadeEmUsoTests : IDisposable
{
    private readonly AppDbContext _db;
    private readonly TipoBeneficioService _service;
    private readonly Guid _tipoId = Guid.NewGuid();

    public TipoBeneficioUnidadeEmUsoTests()
    {
        _db = new AppDbContext(new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options);
        _service = new TipoBeneficioService(_db);

        var agora = DateTime.UtcNow;
        var grupo = new GrupoLojas { Id = Guid.NewGuid(), Nome = "Grupo", CreatedAt = agora };
        var tipo = new TipoBeneficio { Id = _tipoId, Codigo = "VALOR", Nome = "Valor fixo", UnidadeValor = "MONETARIO", Ativo = true, CreatedAt = agora };
        _db.GruposLojas.Add(grupo);
        _db.TiposBeneficio.Add(tipo);
        _db.Campanhas.Add(new Campanha
        {
            Id = Guid.NewGuid(), Nome = "Natal", GrupoId = grupo.Id, Grupo = grupo,
            TipoBeneficioId = _tipoId, TipoBeneficio = tipo, ValorBeneficio = 500,
            DataInicio = agora, DataFim = agora.AddDays(10), Status = "Ativa", CreatedAt = agora
        });
        _db.SaveChanges();
    }

    [Fact]
    public async Task Nao_permite_trocar_a_unidade_de_tipo_em_uso()
    {
        var ex = await Assert.ThrowsAsync<ConflitoException>(() =>
            _service.AtualizarAsync(_tipoId, new AtualizarTipoBeneficioRequest(null, null, "PERCENTUAL", null)));

        Assert.Equal("TIPO_BENEFICIO_EM_USO", ex.Erros.Single().Codigo);
        Assert.Equal("MONETARIO", (await _db.TiposBeneficio.SingleAsync(t => t.Id == _tipoId)).UnidadeValor);
    }

    [Fact]
    public async Task Permite_alterar_nome_e_manter_a_mesma_unidade_mesmo_em_uso()
    {
        var resultado = await _service.AtualizarAsync(_tipoId,
            new AtualizarTipoBeneficioRequest("Novo nome", null, "monetario", null));

        Assert.Equal("Novo nome", resultado.Nome);
        Assert.Equal("MONETARIO", resultado.UnidadeValor);
    }

    [Fact]
    public async Task Permite_trocar_a_unidade_de_tipo_sem_campanhas()
    {
        var livreId = Guid.NewGuid();
        _db.TiposBeneficio.Add(new TipoBeneficio { Id = livreId, Codigo = "LIVRE", Nome = "Livre", UnidadeValor = "MONETARIO", Ativo = true, CreatedAt = DateTime.UtcNow });
        await _db.SaveChangesAsync();

        var resultado = await _service.AtualizarAsync(livreId, new AtualizarTipoBeneficioRequest(null, null, "PERCENTUAL", null));

        Assert.Equal("PERCENTUAL", resultado.UnidadeValor);
    }

    public void Dispose() => _db.Dispose();
}
