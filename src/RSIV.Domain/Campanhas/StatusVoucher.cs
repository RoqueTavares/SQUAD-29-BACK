using System.Globalization;
using System.Text;

namespace RSIV.Domain.Campanhas;

// Valores de Voucher.status. "Expirado" também pode ser gravado, mas hoje é
// calculado na consulta (ver Derivar): um voucher Disponível com validade
// vencida é tratado como Expirado sem precisar de job que atualize a linha.
public static class StatusVoucher
{
    public const string Disponivel = "Disponível";
    public const string Utilizado = "Utilizado";
    public const string Expirado = "Expirado";
    public const string Cancelado = "Cancelado";

    public static readonly IReadOnlyList<string> Todos = [Disponivel, Utilizado, Expirado, Cancelado];

    // Status exibido ao consumidor da API.
    public static string Derivar(string statusGravado, DateTime? dataValidade, DateTime agora) =>
        statusGravado == Disponivel && dataValidade is { } validade && validade < agora
            ? Expirado
            : statusGravado;

    // Aceita "disponivel", "Disponível", "DISPONIVEL"... e devolve o valor canônico.
    public static bool TryNormalizar(string? entrada, out string status)
    {
        status = string.Empty;
        if (string.IsNullOrWhiteSpace(entrada)) return false;

        var procurado = SemAcentos(entrada.Trim());
        foreach (var candidato in Todos)
        {
            if (string.Equals(SemAcentos(candidato), procurado, StringComparison.OrdinalIgnoreCase))
            {
                status = candidato;
                return true;
            }
        }

        return false;
    }

    private static string SemAcentos(string texto)
    {
        var decomposto = texto.Normalize(NormalizationForm.FormD);
        var sb = new StringBuilder(decomposto.Length);
        foreach (var c in decomposto)
            if (CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark)
                sb.Append(c);
        return sb.ToString().Normalize(NormalizationForm.FormC);
    }
}
