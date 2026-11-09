using Microsoft.EntityFrameworkCore;
using RSIV.Application.Vendas;
using RSIV.Domain.Campanhas;
using RSIV.Domain.Exceptions;
using RSIV.Infrastructure.Data;

namespace RSIV.Infrastructure.Services;

// B28 — resgate atômico do voucher.
//
// A troca Disponível -> Utilizado é um UPDATE condicional ("... WHERE status = 'Disponível'"),
// então quem decide a corrida é o banco: com duas requisições simultâneas para o mesmo
// voucher, só uma afeta 1 linha; a outra afeta 0 e recebe 409. A mudança de status e a linha
// em Voucher_Historico são gravadas na mesma transação. Se o chamador já abriu uma transação
// (ex.: o registro da compra, B29), o resgate participa dela.
public class VoucherResgateService(AppDbContext db) : IVoucherResgateService
{
    public async Task ResgatarAsync(Guid voucherId, Guid? transacaoId, Guid? usuarioId, CancellationToken ct = default)
    {
        if (!await TentarResgatarAsync(voucherId, transacaoId, usuarioId, ct))
            throw new ConflitoException(
                "VOUCHER_JA_UTILIZADO",
                "O voucher não está mais disponível para resgate.",
                "voucher");
    }

    public async Task<bool> TentarResgatarAsync(Guid voucherId, Guid? transacaoId, Guid? usuarioId, CancellationToken ct = default)
    {
        var agora = DateTime.UtcNow;

        var abrirTransacaoPropria = db.Database.IsRelational() && db.Database.CurrentTransaction is null;
        await using var transacao = abrirTransacaoPropria
            ? await db.Database.BeginTransactionAsync(ct)
            : null;

        if (!await MarcarComoUtilizadoAsync(voucherId, agora, ct))
            return false; // sem commit: a transação própria (se houver) é descartada

        db.VouchersHistorico.Add(new VoucherHistorico
        {
            Id = Guid.NewGuid(),
            VoucherId = voucherId,
            UsuarioId = usuarioId,
            StatusAnterior = StatusVoucher.Disponivel,
            StatusNovo = StatusVoucher.Utilizado,
            DataAlteracao = agora,
            Observacao = transacaoId is { } id ? $"Resgatado na transação {id}." : "Resgatado."
        });
        db.LogsOperacao.Add(new RSIV.Domain.Comum.LogOperacao
        {
            Id = Guid.NewGuid(),
            Operacao = RSIV.Domain.Comum.OperacaoLog.VoucherUtilizado,
            Entidade = "Voucher",
            EntidadeId = voucherId,
            UsuarioId = usuarioId,
            DataOperacao = agora,
            Detalhes = transacaoId is { } t ? $"Transação {t}." : null
        });
        await db.SaveChangesAsync(ct);

        if (transacao is not null)
            await transacao.CommitAsync(ct);

        return true;
    }

    private async Task<bool> MarcarComoUtilizadoAsync(Guid voucherId, DateTime agora, CancellationToken ct)
    {
        if (db.Database.IsRelational())
        {
            var afetadas = await db.Vouchers
                .Where(v => v.Id == voucherId && v.Status == StatusVoucher.Disponivel)
                .ExecuteUpdateAsync(s => s
                    .SetProperty(v => v.Status, StatusVoucher.Utilizado)
                    .SetProperty(v => v.DataUtilizacao, agora)
                    .SetProperty(v => v.UpdatedAt, agora), ct);
            return afetadas == 1;
        }

        // Provedores não relacionais (InMemory, usado nos testes) não suportam ExecuteUpdate
        // nem travam linhas: aqui vale só a verificação sequencial. A garantia contra
        // concorrência vem do UPDATE condicional acima, no PostgreSQL.
        var voucher = await db.Vouchers.FirstOrDefaultAsync(v => v.Id == voucherId, ct);
        if (voucher is not { Status: StatusVoucher.Disponivel })
            return false;

        voucher.Status = StatusVoucher.Utilizado;
        voucher.DataUtilizacao = agora;
        voucher.UpdatedAt = agora;
        return true;
    }
}
