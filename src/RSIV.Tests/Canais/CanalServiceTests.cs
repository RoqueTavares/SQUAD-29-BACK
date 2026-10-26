using Microsoft.EntityFrameworkCore;
using RSIV.Application.Canais.DTOs;
using RSIV.Infrastructure.Data;
using RSIV.Infrastructure.Services;

namespace RSIV.Tests.Canais;

public class CanalServiceTests : IDisposable
{
    private readonly AppDbContext _db;
    private readonly CanalService _service;

    public CanalServiceTests()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        _db = new AppDbContext(options);
        _service = new CanalService(_db);
    }

    [Fact]
    public async Task Criar_ComNomeValido_CriaCanal()
    {
        var canal = await _service.CriarAsync(new CriarCanalRequest("Instagram", "Ativo"));

        Assert.NotEqual(Guid.Empty, canal.Id);
        Assert.Equal("Instagram", canal.Nome);
    }

    [Fact]
    public async Task Listar_RetornaPaginado()
    {
        await _service.CriarAsync(new CriarCanalRequest("Canal A", "Ativo"));
        await _service.CriarAsync(new CriarCanalRequest("Canal B", "Ativo"));
        await _service.CriarAsync(new CriarCanalRequest("Canal C", "Ativo"));

        var pagina = await _service.ListarAsync(page: 1, pageSize: 2);

        Assert.Equal(3, pagina.Total);
        Assert.Equal(2, pagina.Items.Count());
        Assert.Equal(1, pagina.Page);
        Assert.Equal(2, pagina.PageSize);
    }

    [Fact]
    public async Task Atualizar_Existente_AlteraNome()
    {
        var criado = await _service.CriarAsync(new CriarCanalRequest("Instagram", "Ativo"));

        var atualizado = await _service.AtualizarAsync(criado.Id, new AtualizarCanalRequest("Instagram Ads", null));

        Assert.NotNull(atualizado);
        Assert.Equal("Instagram Ads", atualizado!.Nome);
    }

    [Fact]
    public async Task ObterPorId_Inexistente_RetornaNulo()
    {
        Assert.Null(await _service.ObterPorIdAsync(Guid.NewGuid()));
    }

    [Fact]
    public async Task Excluir_Existente_Remove()
    {
        var criado = await _service.CriarAsync(new CriarCanalRequest("Instagram", "Ativo"));

        var excluido = await _service.ExcluirAsync(criado.Id);

        Assert.True(excluido);
        Assert.Null(await _service.ObterPorIdAsync(criado.Id));
    }

    public void Dispose() => _db.Dispose();
}
