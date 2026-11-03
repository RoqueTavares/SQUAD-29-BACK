using System.Threading.Channels;
using RSIV.Application.Vendas;

namespace RSIV.Infrastructure.Services;

// Fila em memória (Channel): a API publica o id da compra e responde; o worker consome.
// Limitação conhecida: o que estiver na fila se perde se o processo cair. Como a geração é
// idempotente, basta reprocessar a compra para recuperar (chave única transacao_origem_id + campanha_id).
public class FilaGeracaoVoucher : IFilaGeracaoVoucher
{
    private readonly Channel<Guid> _canal = Channel.CreateUnbounded<Guid>(new UnboundedChannelOptions
    {
        SingleReader = true
    });

    public ChannelReader<Guid> Leitor => _canal.Reader;

    public ValueTask EnfileirarAsync(Guid transacaoId, CancellationToken ct = default) =>
        _canal.Writer.WriteAsync(transacaoId, ct);
}
