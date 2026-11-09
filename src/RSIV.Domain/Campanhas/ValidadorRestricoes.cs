using RSIV.Domain.Comum;

namespace RSIV.Domain.Campanhas;

public class ValidadorRestricoes
{
    public ResultadoValidacaoRestricoes Validar(
        Campanha campanha,
        Cliente cliente,
        decimal valorCompra,
        Canal canal,
        DateTime data)
    {
        var restricao = campanha.Restricao;
        var motivos = new List<MotivoRejeicao>();

        if (restricao is not null)
        {
            if (restricao.ValorMinimo is { } valorMinimo && valorCompra < valorMinimo)
                motivos.Add(new MotivoRejeicao(
                    "VALOR_MINIMO_NAO_ATENDIDO",
                    "O valor da compra é inferior ao valor mínimo exigido."));

            if (restricao.LimiteUsoCliente is { } limiteUso)
            {
                var usosDoCliente = cliente.Vouchers.Count(v =>
                    v.CampanhaId == campanha.Id && v.DataUtilizacao is not null);

                if (usosDoCliente >= limiteUso)
                    motivos.Add(new MotivoRejeicao(
                        "LIMITE_USO_EXCEDIDO",
                        "O limite de uso por cliente já foi atingido."));
            }

            if ((restricao.DataInicioValidade is { } inicio && data < inicio) ||
                (restricao.DataFimValidade is { } fim && data > FimDoPeriodo(fim)))
                motivos.Add(new MotivoRejeicao(
                    "FORA_DO_PERIODO_DE_VALIDADE",
                    "A data informada está fora do período de validade da campanha."));
        }

        if (campanha.Canais.Count > 0 && !campanha.Canais.Any(c => c.CanalId == canal.Id))
            motivos.Add(new MotivoRejeicao(
                "CANAL_NAO_PERMITIDO",
                "O canal informado não é permitido para esta campanha."));

        return new ResultadoValidacaoRestricoes(motivos.Count == 0, motivos);
    }

    // Datas sem hora (meia-noite) valem até o fim do dia, como na validade do voucher.
    private static DateTime FimDoPeriodo(DateTime fim) =>
        fim.TimeOfDay == TimeSpan.Zero ? fim.Date.AddDays(1).AddTicks(-1) : fim;
}
