using Microsoft.EntityFrameworkCore;
using RSIV.Application.Campanhas.DTOs;
using RSIV.Domain.Campanhas;
using RSIV.Domain.Comum;
using RSIV.Domain.Exceptions;
using RSIV.Infrastructure.Data;
using RSIV.Infrastructure.Services;

namespace RSIV.Tests.Campanhas;

public class CampanhaGrupoLojasTests : IDisposable
{
    private readonly AppDbContext _db;
    private readonly CampanhaService _service;

    private readonly Guid _grupoAId = Guid.NewGuid();
    private readonly Guid _grupoBId = Guid.NewGuid();
    private readonly Guid _tipoBeneficioId = Guid.NewGuid();

    public CampanhaGrupoLojasTests()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        _db = new AppDbContext(options);
        _service = new CampanhaService(_db, new CampanhaPublicacaoValidator(_db));

        _db.GruposLojas.AddRange(
            new GrupoLojas { Id = _grupoAId, Nome = "Grupo A", CreatedAt = DateTime.UtcNow },
            new GrupoLojas { Id = _grupoBId, Nome = "Grupo B", CreatedAt = DateTime.UtcNow }
        );

        _db.TiposBeneficio.Add(new TipoBeneficio
        {
            Id = _tipoBeneficioId,
            Codigo = "TESTE",
            Nome = "Benefício teste",
            CreatedAt = DateTime.UtcNow
        });

        _db.SaveChanges();
    }

    [Fact]
    public async Task Criar_ComLojasDoMesmoGrupo_CriaCampanha()
    {
        var loja1 = await CriarLoja(_grupoAId, "Loja 1");
        var loja2 = await CriarLoja(_grupoAId, "Loja 2");

        var campanha = await _service.CriarAsync(
            NovaCampanha(_grupoAId, [loja1.Id, loja2.Id]));

        Assert.Equal(_grupoAId, campanha.GrupoLojasId);
        Assert.Equal(2, campanha.LojaIds.Count);
    }

    [Fact]
    public async Task Criar_ComLojaDeOutroGrupo_LancaValidacaoException()
    {
        var lojaA = await CriarLoja(_grupoAId, "Loja A");
        var lojaB = await CriarLoja(_grupoBId, "Loja B");

        await Assert.ThrowsAsync<ValidacaoException>(() =>
            _service.CriarAsync(
                NovaCampanha(_grupoAId, [lojaA.Id, lojaB.Id])));
    }

    [Fact]
    public async Task Atualizar_TrocandoGrupoSemTrocarLojas_RejeitaOperacao()
    {
        var loja = await CriarLoja(_grupoAId, "Loja A");

        var campanha = await _service.CriarAsync(
            NovaCampanha(_grupoAId, [loja.Id]));

        await Assert.ThrowsAsync<ValidacaoException>(() =>
            _service.AtualizarAsync(
                campanha.Id,
                new AtualizarCampanhaRequest(
                    null, null, null, _grupoBId, null, null, null)));
    }

    [Fact]
    public async Task Atualizar_ComLojasDeOutroGrupo_RejeitaOperacao()
    {
        var lojaA = await CriarLoja(_grupoAId, "Loja A");
        var lojaB = await CriarLoja(_grupoBId, "Loja B");

        var campanha = await _service.CriarAsync(
            NovaCampanha(_grupoAId, [lojaA.Id]));

        await Assert.ThrowsAsync<ValidacaoException>(() =>
            _service.AtualizarAsync(
                campanha.Id,
                new AtualizarCampanhaRequest(
                    null, null, null, _grupoAId, null, [lojaB.Id], null)));
    }

    private async Task<Loja> CriarLoja(Guid grupoId, string nome)
    {
        var loja = new Loja
        {
            Id = Guid.NewGuid(),
            GrupoId = grupoId,
            Nome = nome,
            Status = "Ativo",
            CreatedAt = DateTime.UtcNow
        };

        _db.Lojas.Add(loja);
        await _db.SaveChangesAsync();

        return loja;
    }

    private CriarCampanhaRequest NovaCampanha(
        Guid grupoId,
        List<Guid> lojaIds)
    {
        return new CriarCampanhaRequest(
            "Campanha teste",
            DateTime.UtcNow.Date,
            DateTime.UtcNow.Date.AddDays(30),
            grupoId,
            _tipoBeneficioId,
            lojaIds,
            []);
    }

    public void Dispose() => _db.Dispose();
}