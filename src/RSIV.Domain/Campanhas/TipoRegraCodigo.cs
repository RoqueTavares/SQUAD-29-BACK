namespace RSIV.Domain.Campanhas;

// Códigos dos tipos de regra suportados pelo sistema. Correspondem ao campo
// `codigo` da tabela Tipo_Regra e formam o contrato entre a configuração das
// regras (B18) e a avaliação delas pelo MotorDeRegras (B19).
public static class TipoRegraCodigo
{
    public const string ValorMinimo = "VALOR_MINIMO";
    public const string ItemEspecifico = "ITEM_ESPECIFICO";
    public const string Categoria = "CATEGORIA";

    public static readonly IReadOnlySet<string> Todos =
        new HashSet<string> { ValorMinimo, ItemEspecifico, Categoria };
}
