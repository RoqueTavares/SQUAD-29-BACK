using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using RSIV.Domain.Comum;

namespace RSIV.Infrastructure.Data.Configurations.Comum;

public class RefreshTokenConfiguration : IEntityTypeConfiguration<RefreshToken>
{
    public void Configure(EntityTypeBuilder<RefreshToken> builder)
    {
        builder.ToTable("Refresh_Token");

        builder.HasKey(x => x.Id).HasName("pk_refresh_token");

        builder.Property(x => x.Id).HasColumnName("id").HasColumnType("uuid").HasDefaultValueSql("gen_random_uuid()");
        builder.Property(x => x.UsuarioId).HasColumnName("usuario_id").HasColumnType("uuid");
        builder.Property(x => x.TokenHash).HasColumnName("token_hash").HasMaxLength(64).IsRequired();
        builder.Property(x => x.CreatedAt).HasColumnName("created_at").HasColumnType("timestamp with time zone").HasDefaultValueSql("now()");
        builder.Property(x => x.ExpiraEm).HasColumnName("expira_em").HasColumnType("timestamp with time zone");
        builder.Property(x => x.RevogadoEm).HasColumnName("revogado_em").HasColumnType("timestamp with time zone");

        builder.HasIndex(x => x.TokenHash).IsUnique().HasDatabaseName("ux_refresh_token_token_hash");

        builder.HasOne(x => x.Usuario)
            .WithMany()
            .HasForeignKey(x => x.UsuarioId)
            .HasConstraintName("fk_refresh_token_usuario_usuario_id")
            .OnDelete(DeleteBehavior.Cascade);
    }
}
