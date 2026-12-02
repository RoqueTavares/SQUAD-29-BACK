using Microsoft.EntityFrameworkCore;
using RSIV.Application.Vendas;
using RSIV.Domain.Campanhas;
using RSIV.Domain.Comum;
using RSIV.Domain.Enums;
using RSIV.Domain.Vendas;
using RSIV.Infrastructure.Data;

namespace RSIV.Infrastructure.Services;

// B27 — valida o uso de um voucher numa compra, reunindo as restrições (B14/ValidadorRestricoes)
// e as regras da campanha (B19/MotorDeRegras). Não altera nada no banco.
public class VoucherValidador(
    AppDbContext db,
    ValidadorRestricoes validadorRestricoes,
    MotorDeRegras motorDeRegras) : IVoucherValidador
{
    public async Task<ResultadoValidacaoVoucher> ValidarAsync(
        string codigo,
        Guid clienteId,
        Guid lojaId,
        Canal canal,
        ContextoTransacao contexto,
        DateTime agora,
        CancellationToken ct = default)
    {
        var codigoNormalizado = codigo.Trim();

        var voucher = await db.Vouchers
            .AsNoTracking()
            .Include(v => v.Campanha).ThenInclude(c => c.TipoBeneficio)
            .Include(v => v.Campanha).ThenInclude(c => c.Restricao)
            .Include(v => v.Campanha).ThenInclude(c => c.Canais)
            .Include(v => v.Campanha).ThenInclude(c => c.Lojas)
            .Include(v => v.Campanha).ThenInclude(c => c.Regras).ThenInclude(r => r.TipoRegra)
            .FirstOrDefaultAsync(v => v.Codigo == codigoNormalizado, ct);

        // Inexistente e "de outro cliente" recebem a mesma resposta: caso contrário, quem tem a chave do PDV
        // conseguiria descobrir quais códigos existem e a qual cliente pertencem.
        if (voucher is null || voucher.ClienteId != clienteId)
            return Rejeitado(null, "VOUCHER_INVALIDO", "Voucher inválido para este cliente.");

        if (voucher.Status != StatusVoucher.Disponivel)
            return Rejeitado(voucher, voucher.Status switch
            {
                StatusVoucher.Utilizado => ("VOUCHER_JA_UTILIZADO", "O voucher já foi utilizado."),
                StatusVoucher.Cancelado => ("VOUCHER_CANCELADO", "O voucher foi cancelado."),
                StatusVoucher.Expirado => ("VOUCHER_EXPIRADO", "O voucher está expirado."),
                _ => ("VOUCHER_INDISPONIVEL", "O voucher não está disponível.")
            });

        if (voucher.DataValidade is { } validade && validade < agora)
            return Rejeitado(voucher, "VOUCHER_EXPIRADO", "O voucher está expirado.");

        var campanha = voucher.Campanha;
        var motivos = new List<MotivoRejeicao>();

        if (SituacaoCampanhaRegras.Calcular(campanha, agora.Date) != SituacaoCampanha.Ativa)
            motivos.Add(new MotivoRejeicao("CAMPANHA_NAO_ATIVA", "A campanha do voucher não está ativa."));

        if (campanha.Lojas.Count > 0 && campanha.Lojas.All(l => l.LojaId != lojaId))
            motivos.Add(new MotivoRejeicao("LOJA_NAO_PERMITIDA", "A loja informada não participa da campanha."));

        // ValidadorRestricoes conta o uso do cliente pela coleção Vouchers: carregamos só os da campanha.
        var campanhaId = campanha.Id;
        var cliente = await db.Clientes
            .AsNoTracking()
            .Include(c => c.Vouchers.Where(v => v.CampanhaId == campanhaId))
            .FirstAsync(c => c.Id == clienteId, ct);

        var restricoes = validadorRestricoes.Validar(campanha, cliente, contexto.ValorTotal, canal, agora);
        motivos.AddRange(restricoes.Motivos);

        if (!motorDeRegras.Avaliar(campanha, contexto))
            motivos.Add(new MotivoRejeicao("REGRAS_NAO_ATENDIDAS", "A compra não cumpre as regras da campanha."));

        return new ResultadoValidacaoVoucher(motivos.Count == 0, voucher, motivos);
    }

    private static ResultadoValidacaoVoucher Rejeitado(Voucher? voucher, string codigo, string mensagem) =>
        new(false, voucher, [new MotivoRejeicao(codigo, mensagem)]);

    private static ResultadoValidacaoVoucher Rejeitado(Voucher? voucher, (string Codigo, string Mensagem) motivo) =>
        Rejeitado(voucher, motivo.Codigo, motivo.Mensagem);
}
