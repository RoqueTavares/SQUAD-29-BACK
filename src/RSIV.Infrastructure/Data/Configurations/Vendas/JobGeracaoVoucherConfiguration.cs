using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using RSIV.Domain.Vendas;

namespace RSIV.Infrastructure.Data.Configurations.Vendas;

public class JobGeracaoVoucherConfiguration : IEntityTypeConfiguration<JobGeracaoVoucher>
{
    public void Configure(EntityTypeBuilder<JobGeracaoVoucher> builder)
    {
        builder.ToTable("Job_Geracao_Voucher");

        builder.HasKey(x => x.Id).HasName("pk_job_geracao_voucher");

        builder.Property(x => x.Id).HasColumnName("id").HasColumnType("uuid").HasDefaultValueSql("gen_random_uuid()");
        builder.Property(x => x.TransacaoId).HasColumnName("transacao_id").HasColumnType("uuid").IsRequired();
        builder.Property(x => x.Status).HasColumnName("status").HasConversion<string>().HasMaxLength(30).IsRequired();
        builder.Property(x => x.Tentativas).HasColumnName("tentativas").HasDefaultValue(0).IsRequired();
        // Token de concorrência: duas instâncias que reivindicam o mesmo job disputam a gravação
        // e a que perder não processa o job.
        builder.Property(x => x.Versao).HasColumnName("versao").HasDefaultValue(0).IsConcurrencyToken().IsRequired();
        builder.Property(x => x.ProximaTentativaEm).HasColumnName("proxima_tentativa_em").HasColumnType("timestamp with time zone").IsRequired();
        builder.Property(x => x.UltimoErro).HasColumnName("ultimo_erro").HasMaxLength(1000);
        builder.Property(x => x.CriadoEm).HasColumnName("criado_em").HasColumnType("timestamp with time zone").HasDefaultValueSql("now()").IsRequired();
        builder.Property(x => x.ConcluidoEm).HasColumnName("concluido_em").HasColumnType("timestamp with time zone");

        builder.HasIndex(x => new { x.Status, x.ProximaTentativaEm }).HasDatabaseName("ix_job_geracao_voucher_status_proxima_tentativa");
        builder.HasIndex(x => x.TransacaoId).HasDatabaseName("ix_job_geracao_voucher_transacao_id");

        builder.HasOne(x => x.Transacao)
            .WithMany()
            .HasForeignKey(x => x.TransacaoId)
            .HasConstraintName("fk_job_geracao_voucher_transacao_transacao_id")
            .OnDelete(DeleteBehavior.Restrict);
    }
}
