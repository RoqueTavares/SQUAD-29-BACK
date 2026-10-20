using Microsoft.EntityFrameworkCore;
using RSIV.Infrastructure.Data;
using RSIV.Infrastructure.Services;

namespace RSIV.Tests.Clientes;

public class ClienteServiceTests : IDisposable
{
    private readonly AppDbContext _db;
    private readonly ClienteService _service;

    public ClienteServiceTests()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        _db = new AppDbContext(options);
        _service = new ClienteService(_db);
    }

    [Fact]
    public async Task CriarOuSincronizar_ComCpfNovo_CriaCliente()
    {
        var (cliente, criado) = await _service.CriarOuSincronizarAsync("12345678900", "Maria Silva");

        Assert.True(criado);
        Assert.NotEqual(Guid.Empty, cliente.Id);
        Assert.Equal("12345678900", cliente.Cpf);
        Assert.Equal("Maria Silva", cliente.Nome);
        Assert.Equal(cliente.CreatedAt, cliente.UpdatedAt);
    }

    [Fact]
    public async Task CriarOuSincronizar_ComCpfExistente_AtualizaNomeSemDuplicar()
    {
        var (original, _) = await _service.CriarOuSincronizarAsync("12345678900", "Maria Silva");

        var (sincronizado, criado) = await _service.CriarOuSincronizarAsync("12345678900", "Maria Souza");

        Assert.False(criado);
        Assert.Equal(original.Id, sincronizado.Id);
        Assert.Equal("Maria Souza", sincronizado.Nome);
        Assert.Single(_db.Clientes);
    }

    [Fact]
    public async Task ObterPorId_ComClienteExistente_RetornaDados()
    {
        var (criado, _) = await _service.CriarOuSincronizarAsync("12345678900", "Maria Silva");

        var encontrado = await _service.ObterPorIdAsync(criado.Id);

        Assert.NotNull(encontrado);
        Assert.Equal(criado.Id, encontrado!.Id);
        Assert.Equal("Maria Silva", encontrado.Nome);
    }

    [Fact]
    public async Task ObterPorId_ComIdInexistente_RetornaNulo()
    {
        var encontrado = await _service.ObterPorIdAsync(Guid.NewGuid());

        Assert.Null(encontrado);
    }

    public void Dispose() => _db.Dispose();
}
