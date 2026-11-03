using Microsoft.EntityFrameworkCore;
using RSIV.Application.GruposLojas.DTOs;
using RSIV.Domain.Comum;
using RSIV.Domain.Exceptions;
using RSIV.Infrastructure.Data;
using RSIV.Infrastructure.Services;

namespace RSIV.Tests.GruposLojas;

public class GrupoLojasServiceTests : IDisposable
{
    private readonly AppDbContext _db;
    private readonly GrupoLojasService _service;

    public GrupoLojasServiceTests()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        _db = new AppDbContext(options);
        _service = new GrupoLojasService(_db);
    }

    [Fact]
    public async Task Criar_ComNomeValido_CriaGrupo()
    {
        var grupo = await _service.CriarAsync(
            new CriarGrupoLojasRequest("Grupo Teste"));

        Assert.NotEqual(Guid.Empty, grupo.Id);
        Assert.Equal("Grupo Teste", grupo.Nome);
    }

    [Fact]
    public async Task Criar_ComNomeVazio_LancaValidacaoException()
    {
        await Assert.ThrowsAsync<ValidacaoException>(() =>
            _service.CriarAsync(new CriarGrupoLojasRequest("   ")));
    }

    [Fact]
    public async Task Listar_RetornaGruposPaginados()
    {
        await _service.CriarAsync(new CriarGrupoLojasRequest("Grupo A"));
        await _service.CriarAsync(new CriarGrupoLojasRequest("Grupo B"));
        await _service.CriarAsync(new CriarGrupoLojasRequest("Grupo C"));

        var resultado = await _service.ListarAsync(1, 2);

        Assert.Equal(3, resultado.Total);
        Assert.Equal(2, resultado.Items.Count());
    }

    [Fact]
    public async Task ObterPorId_Existente_RetornaGrupo()
    {
        var criado = await _service.CriarAsync(
            new CriarGrupoLojasRequest("Grupo Teste"));

        var grupo = await _service.ObterPorIdAsync(criado.Id);

        Assert.NotNull(grupo);
        Assert.Equal(criado.Id, grupo!.Id);
    }

    [Fact]
    public async Task ObterPorId_Inexistente_RetornaNulo()
    {
        var grupo = await _service.ObterPorIdAsync(Guid.NewGuid());

        Assert.Null(grupo);
    }

    [Fact]
    public async Task Atualizar_ComNomeValido_AtualizaGrupo()
    {
        var criado = await _service.CriarAsync(
            new CriarGrupoLojasRequest("Grupo Antigo"));

        var atualizado = await _service.AtualizarAsync(
            criado.Id,
            new AtualizarGrupoLojasRequest("Grupo Novo"));

        Assert.NotNull(atualizado);
        Assert.Equal("Grupo Novo", atualizado!.Nome);
    }

    [Fact]
    public async Task Atualizar_Inexistente_RetornaNulo()
    {
        var resultado = await _service.AtualizarAsync(
            Guid.NewGuid(),
            new AtualizarGrupoLojasRequest("Grupo Novo"));

        Assert.Null(resultado);
    }

    [Fact]
    public async Task Excluir_SemVinculos_RemoveGrupo()
    {
        var criado = await _service.CriarAsync(
            new CriarGrupoLojasRequest("Grupo Teste"));

        var excluido = await _service.ExcluirAsync(criado.Id);

        Assert.True(excluido);
        Assert.Null(await _service.ObterPorIdAsync(criado.Id));
    }

    [Fact]
    public async Task Excluir_Inexistente_RetornaFalso()
    {
        var excluido = await _service.ExcluirAsync(Guid.NewGuid());

        Assert.False(excluido);
    }

    [Fact]
    public async Task Excluir_ComLojaVinculada_LancaConflitoException()
    {
        var grupo = await _service.CriarAsync(
            new CriarGrupoLojasRequest("Grupo Teste"));

        _db.Lojas.Add(new Loja
        {
            Id = Guid.NewGuid(),
            GrupoId = grupo.Id,
            Nome = "Loja Teste",
            Status = "Ativo",
            CreatedAt = DateTime.UtcNow
        });

        await _db.SaveChangesAsync();

        await Assert.ThrowsAsync<ConflitoException>(() =>
            _service.ExcluirAsync(grupo.Id));
    }

    public void Dispose() => _db.Dispose();
}
