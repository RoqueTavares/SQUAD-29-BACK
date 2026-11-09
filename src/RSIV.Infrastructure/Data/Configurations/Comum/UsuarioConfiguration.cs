using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using RSIV.Domain.Comum;

namespace RSIV.Infrastructure.Data.Configurations.Comum;

public class UsuarioConfiguration : IEntityTypeConfiguration<Usuario>
{
    public void Configure(EntityTypeBuilder<Usuario> builder)
    {
        builder.ToTable("Usuario", t =>
        {
            t.HasCheckConstraint("ck_usuario_perfil", "perfil IN ('Administrador', 'Gestor', 'Personalizado', 'Cliente')");
            t.HasCheckConstraint("ck_usuario_perfil_acesso", "(perfil = 'Personalizado') = (perfil_acesso_id IS NOT NULL)");
            t.HasCheckConstraint("ck_usuario_cliente", "(perfil = 'Cliente') = (cliente_id IS NOT NULL)");
        });

        builder.HasKey(x => x.Id).HasName("pk_usuario");

        builder.Property(x => x.Id).HasColumnName("id").HasColumnType("uuid").HasDefaultValueSql("gen_random_uuid()");
        builder.Property(x => x.Nome).HasColumnName("nome").HasMaxLength(200).IsRequired();
        builder.Property(x => x.Email).HasColumnName("email").HasMaxLength(255).IsRequired();
        builder.Property(x => x.SenhaHash).HasColumnName("senha_hash").HasMaxLength(255).IsRequired();
        builder.Property(x => x.Perfil).HasColumnName("perfil").HasMaxLength(30).IsRequired();
        builder.Property(x => x.Ativo).HasColumnName("ativo").HasDefaultValue(true);
        builder.Property(x => x.GrupoId).HasColumnName("grupo_id").HasColumnType("uuid");
        builder.Property(x => x.PerfilAcessoId).HasColumnName("perfil_acesso_id").HasColumnType("uuid");
        builder.Property(x => x.ClienteId).HasColumnName("cliente_id").HasColumnType("uuid");
        builder.Property(x => x.CreatedAt).HasColumnName("created_at").HasColumnType("timestamp with time zone").HasDefaultValueSql("now()");
        builder.Property(x => x.UpdatedAt).HasColumnName("updated_at").HasColumnType("timestamp with time zone");

        builder.HasIndex(x => x.Email).IsUnique().HasDatabaseName("ux_usuario_email");
        builder.HasIndex(x => x.GrupoId).HasDatabaseName("ix_usuario_grupo_id");

        builder.HasIndex(x => x.PerfilAcessoId).HasDatabaseName("ix_usuario_perfil_acesso_id");

        builder.HasIndex(x => x.ClienteId).IsUnique().HasFilter("cliente_id IS NOT NULL").HasDatabaseName("ux_usuario_cliente_id");

        builder.HasOne(x => x.Cliente)
            .WithOne(x => x.Usuario)
            .HasForeignKey<Usuario>(x => x.ClienteId)
            .HasConstraintName("fk_usuario_cliente_cliente_id")
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.PerfilAcesso)
            .WithMany(x => x.Usuarios)
            .HasForeignKey(x => x.PerfilAcessoId)
            .HasConstraintName("fk_usuario_perfil_acesso_perfil_acesso_id")
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.Grupo)
            .WithMany(x => x.Usuarios)
            .HasForeignKey(x => x.GrupoId)
            .HasConstraintName("fk_usuario_grupo_lojas_grupo_id")
            .OnDelete(DeleteBehavior.Restrict);
    }
}
