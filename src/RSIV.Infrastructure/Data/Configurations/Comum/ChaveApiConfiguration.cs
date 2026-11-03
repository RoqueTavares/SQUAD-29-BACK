using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using RSIV.Domain.Comum;

namespace RSIV.Infrastructure.Data.Configurations.Comum;

public class ChaveApiConfiguration : IEntityTypeConfiguration<ChaveApi>
{
    public void Configure(EntityTypeBuilder<ChaveApi> builder)
    {
        builder.ToTable("Chave_Api");

        builder.HasKey(x => x.Id).HasName("pk_chave_api");

        builder.Property(x => x.Id).HasColumnName("id").HasColumnType("uuid").HasDefaultValueSql("gen_random_uuid()");
        builder.Property(x => x.Nome).HasColumnName("nome").HasMaxLength(100).IsRequired();
        builder.Property(x => x.Hash).HasColumnName("hash").HasMaxLength(64).IsRequired();
        builder.Property(x => x.Ativo).HasColumnName("ativo").HasDefaultValue(true);
        builder.Property(x => x.CreatedAt).HasColumnName("created_at").HasColumnType("timestamp with time zone").HasDefaultValueSql("now()");

        builder.HasIndex(x => x.Hash).IsUnique().HasDatabaseName("ux_chave_api_hash");
    }
}
