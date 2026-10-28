using RSIV.Domain.Comum;
using Microsoft.EntityFrameworkCore;
using RSIV.Application.Lojas.DTOs;
using RSIV.Infrastructure.Data;
using RSIV.Infrastructure.Services;

namespace RSIV.Tests.Lojas;

public class LojaServiceTests : IDisposable
{
    private readonly AppDbContext _db;
    private readonly LojaService _service;
    private readonly Guid _grupoId = Guid.NewGuid();

    public LojaServiceTests()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        _db = new AppDbContext(options);
        _service = new LojaService(_db);
        _db.GruposLojas.Add(new GrupoLojas { Id = _grupoId, Nome = "Grupo Teste", CreatedAt = DateTime.UtcNow });
        _db.SaveChanges();
    }

    [Fact]
    public async Task Criar_ComDadosValidos_CriaLoja()
    {
        var loja = await _service.CriarAsync(new CriarLojaRequest(_grupoId, "Loja Centro", null, "Ativo"));

        Assert.NotEqual(Guid.Empty, loja.Id);
        Assert.Equal("Loja Centro", loja.Nome);
        Assert.Equal(_grupoId, loja.GrupoId);
    }

    [Fact]
    public async Task Listar_RetornaPaginado()
    {
        await _service.CriarAsync(new CriarLojaRequest(_grupoId, "Loja A", null, "Ativo"));
        await _service.CriarAsync(new CriarLojaRequest(_grupoId, "Loja B", null, "Ativo"));
        await _service.CriarAsync(new CriarLojaRequest(_grupoId, "Loja C", null, "Ativo"));

        var pagina = await _service.ListarAsync(page: 1, pageSize: 2, grupoId: null);

        Assert.Equal(3, pagina.Total);
        Assert.Equal(2, pagina.Items.Count());
        Assert.Equal(1, pagina.Page);
        Assert.Equal(2, pagina.PageSize);
    }

    [Fact]
    public async Task Atualizar_ComCamposNulos_MantemValores()
    {
        var criada = await _service.CriarAsync(new CriarLojaRequest(_grupoId, "Loja Centro", null, "Ativo"));

        var atualizada = await _service.AtualizarAsync(criada.Id, new AtualizarLojaRequest("Loja Centro Novo", null, null));

        Assert.NotNull(atualizada);
        Assert.Equal("Loja Centro Novo", atualizada!.Nome);
        Assert.Equal(_grupoId, atualizada.GrupoId);
    }

    [Fact]
    public async Task Atualizar_Inexistente_RetornaNulo()
    {
        var atualizada = await _service.AtualizarAsync(Guid.NewGuid(), new AtualizarLojaRequest("X", null, null));

        Assert.Null(atualizada);
    }

    [Fact]
    public async Task Excluir_Existente_Remove()
    {
        var criada = await _service.CriarAsync(new CriarLojaRequest(_grupoId, "Loja Centro", null, "Ativo"));

        var excluida = await _service.ExcluirAsync(criada.Id);

        Assert.True(excluida);
        Assert.Null(await _service.ObterPorIdAsync(criada.Id));
    }

    [Fact]
    public async Task Excluir_Inexistente_RetornaFalso()
    {
        Assert.False(await _service.ExcluirAsync(Guid.NewGuid()));
    }

    public void Dispose() => _db.Dispose();
}
