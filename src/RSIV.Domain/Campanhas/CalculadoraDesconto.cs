namespace RSIV.Domain.Campanhas;

// Calcula o desconto de um voucher conforme o Tipo_Beneficio da campanha.
// PERCENTUAL: valorBeneficio é a porcentagem (10 = 10%). MONETARIO: valor fixo.
// O desconto nunca é negativo nem maior que o total da compra. Tipos sem efeito
// monetário direto (PONTOS, UNIDADE) não geram desconto. Se a campanha define um valor
// máximo de desconto, ele limita o resultado (ex.: 20% com teto de R$ 200).
public static class CalculadoraDesconto
{
    public const string Percentual = "PERCENTUAL";
    public const string Monetario = "MONETARIO";

    public static decimal Calcular(string? unidadeValor, decimal? valorBeneficio, decimal valorTotal, decimal? valorMaximoDesconto = null)
    {
        if (valorBeneficio is not { } valor || valor <= 0m || valorTotal <= 0m)
            return 0m;

        var desconto = unidadeValor?.Trim().ToUpperInvariant() switch
        {
            Percentual => valorTotal * valor / 100m,
            Monetario => valor,
            _ => 0m
        };

        desconto = decimal.Round(desconto, 2, MidpointRounding.AwayFromZero);
        if (valorMaximoDesconto is > 0m)
            desconto = Math.Min(desconto, valorMaximoDesconto.Value);

        return Math.Min(desconto, valorTotal);
    }
}
