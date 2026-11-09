using System.Security.Cryptography;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Npgsql;
using RSIV.Application.Vendas;
using RSIV.Domain.Campanhas;
using RSIV.Domain.Vendas;
using RSIV.Infrastructure.Data;

namespace RSIV.Infrastructure.Services;

// B30 — depois da compra gravada, cria um voucher Disponível para cada campanha elegível.
public class GeradorVouchers(
    AppDbContext db,
    MotorDeRegras motorDeRegras,
    ILogger<GeradorVouchers> logger) : IGeradorVouchers
{
    // Sem caracteres ambíguos (0/O, 1/I).
    private const string AlfabetoCodigo = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789";
    private const int TentativasDeCodigo = 5;

    public async Task<int> GerarAsync(Guid transacaoId, CancellationToken ct = default)
    {
        var transacao = await db.TransacoesCompra
            .AsNoTracking()
            .Include(t => t.Itens)
            .FirstOrDefaultAsync(t => t.Id == transacaoId, ct);

        if (transacao is null)
        {
            logger.LogWarning("Geração de vouchers ignorada: transação {TransacaoId} não encontrada.", transacaoId);
            return 0;
        }

        var agora = DateTime.UtcNow;
        var hoje = agora.Date;

        // Campanhas ativas (situação derivada, B22). Como na validação do voucher, uma campanha
        // sem lojas ou sem canais associados vale para todos; com associação, só para os listados.
        var campanhas = await db.Campanhas
            .AsNoTracking()
            .Where(SituacaoCampanhaRegras.PredicadoAtiva(hoje))
            .Where(c => !c.Lojas.Any() || c.Lojas.Any(l => l.LojaId == transacao.LojaId))
            .Where(c => !c.Canais.Any() || c.Canais.Any(x => x.CanalId == transacao.CanalId))
            .Include(c => c.Restricao)
            .Include(c => c.Regras).ThenInclude(r => r.TipoRegra)
            .ToListAsync(ct);

        var contexto = new ContextoTransacao(
            transacao.ClienteId,
            transacao.VendaId,
            transacao.ValorTotal,
            transacao.Itens
                .Select(i => new ItemTransacao(i.ProdutoId, i.CategoriaId, i.Quantidade, i.ValorUnitario))
                .ToList());

        var jaGeradas = (await db.Vouchers
                .AsNoTracking()
                .Where(v => v.TransacaoOrigemId == transacaoId)
                .Select(v => v.CampanhaId)
                .ToListAsync(ct))
            .ToHashSet();

        var geradas = 0;
        foreach (var campanha in campanhas)
        {
            if (jaGeradas.Contains(campanha.Id))
                continue;

            if (!motorDeRegras.Avaliar(campanha, contexto))
                continue;

            if (await CriarVoucherAsync(transacao, campanha, agora, ct))
                geradas++;
        }

        logger.LogInformation("Transação {TransacaoId}: {Geradas} voucher(s) gerado(s).", transacaoId, geradas);
        return geradas;
    }

    private async Task<bool> CriarVoucherAsync(TransacaoCompra transacao, Campanha campanha, DateTime agora, CancellationToken ct)
    {
        var voucherId = Guid.NewGuid();
        var codigo = await GerarCodigoUnicoAsync(ct);

        db.Vouchers.Add(new Voucher
        {
            Id = voucherId,
            Codigo = codigo,
            CampanhaId = campanha.Id,
            ClienteId = transacao.ClienteId,
            TransacaoOrigemId = transacao.Id,
            Status = StatusVoucher.Disponivel,
            DataGeracao = agora,
            DataValidade = Voucher.CalcularValidade(campanha),
            CreatedAt = agora,
            UpdatedAt = agora
        });
        db.VouchersHistorico.Add(new VoucherHistorico
        {
            Id = Guid.NewGuid(),
            VoucherId = voucherId,
            StatusAnterior = null,
            StatusNovo = StatusVoucher.Disponivel,
            DataAlteracao = agora,
            Observacao = $"Gerado pela compra {transacao.Id} (campanha {campanha.Nome})."
        });
        db.LogsOperacao.Add(new RSIV.Domain.Comum.LogOperacao
        {
            Id = Guid.NewGuid(),
            Operacao = RSIV.Domain.Comum.OperacaoLog.VoucherGerado,
            Entidade = "Voucher",
            EntidadeId = voucherId,
            UsuarioId = null,
            DataOperacao = agora,
            Detalhes = codigo
        });

        try
        {
            await db.SaveChangesAsync(ct);
            return true;
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation } pg
                                           && pg.ConstraintName == "ux_voucher_transacao_origem_id_campanha_id")
        {
            // Outra execução (reprocessamento) já gerou o voucher desta compra para esta campanha.
            db.ChangeTracker.Clear();
            logger.LogInformation("Voucher da campanha {CampanhaId} já existe para a transação {TransacaoId}.",
                campanha.Id, transacao.Id);
            return false;
        }
    }

    private async Task<string> GerarCodigoUnicoAsync(CancellationToken ct)
    {
        for (var tentativa = 0; tentativa < TentativasDeCodigo; tentativa++)
        {
            var codigo = NovoCodigo();
            if (!await db.Vouchers.AnyAsync(v => v.Codigo == codigo, ct))
                return codigo;
        }

        throw new InvalidOperationException("Não foi possível gerar um código de voucher único.");
    }

    // Formato RSIV-XXXX-XXXX (8 caracteres aleatórios criptograficamente seguros).
    private static string NovoCodigo()
    {
        Span<char> sufixo = stackalloc char[8];
        for (var i = 0; i < sufixo.Length; i++)
            sufixo[i] = AlfabetoCodigo[RandomNumberGenerator.GetInt32(AlfabetoCodigo.Length)];

        return $"RSIV-{new string(sufixo[..4])}-{new string(sufixo[4..])}";
    }
}
