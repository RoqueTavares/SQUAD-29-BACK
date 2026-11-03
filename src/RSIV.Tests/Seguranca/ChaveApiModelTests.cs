using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Metadata;
using RSIV.Domain.Comum;
using RSIV.Infrastructure.Data;

namespace RSIV.Tests.Seguranca;

public class ChaveApiModelTests
{
    [Fact]
    public void ChaveApi_mapeia_tabela_hash_unico_e_campos_da_b25()
    {
        using var db = CriarContexto();
        var chave = db.GetService<IDesignTimeModel>().Model.FindEntityType(typeof(ChaveApi));

        Assert.NotNull(chave);
        Assert.Equal("Chave_Api", chave.GetTableName());
        Assert.Equal("hash", chave.FindProperty(nameof(ChaveApi.Hash))!.GetColumnName());
        Assert.Equal(64, chave.FindProperty(nameof(ChaveApi.Hash))!.GetMaxLength());
        Assert.False(chave.FindProperty(nameof(ChaveApi.Hash))!.IsNullable);

        var hashIndex = chave.GetIndexes()
            .Single(i => i.Properties.Any(p => p.Name == nameof(ChaveApi.Hash)));
        Assert.True(hashIndex.IsUnique);
        Assert.Equal("ux_chave_api_hash", hashIndex.GetDatabaseName());
    }

    private static AppDbContext CriarContexto() =>
        new(new DbContextOptionsBuilder<AppDbContext>()
            .UseNpgsql("Host=localhost;Database=rsiv;Username=rsiv_user")
            .Options);
}
