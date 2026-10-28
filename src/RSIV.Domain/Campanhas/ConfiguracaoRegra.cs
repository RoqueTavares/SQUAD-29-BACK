using System.Text.Json;

namespace RSIV.Domain.Campanhas;

// Serializa/lê o campo `configuracao` (jsonb) de Campanha_Regra. Centraliza o
// contrato das chaves para que a gravação (B18) e a leitura pelos avaliadores
// (B19) nunca divirjam.
public static class ConfiguracaoRegra
{
    public const string ChaveProdutoIds = "produto_ids";
    public const string ChaveCategoriaIds = "categoria_ids";

    public static string SerializarProdutoIds(IEnumerable<Guid> ids) => Serializar(ChaveProdutoIds, ids);
    public static string SerializarCategoriaIds(IEnumerable<Guid> ids) => Serializar(ChaveCategoriaIds, ids);

    public static IReadOnlyList<Guid> LerProdutoIds(string? configuracao) => Ler(configuracao, ChaveProdutoIds);
    public static IReadOnlyList<Guid> LerCategoriaIds(string? configuracao) => Ler(configuracao, ChaveCategoriaIds);

    private static string Serializar(string chave, IEnumerable<Guid> ids)
    {
        var distintos = ids.Distinct().ToList();
        return JsonSerializer.Serialize(new Dictionary<string, List<Guid>> { [chave] = distintos });
    }

    private static IReadOnlyList<Guid> Ler(string? configuracao, string chave)
    {
        if (string.IsNullOrWhiteSpace(configuracao))
            return [];

        using var doc = JsonDocument.Parse(configuracao);
        if (!doc.RootElement.TryGetProperty(chave, out var array) || array.ValueKind != JsonValueKind.Array)
            return [];

        var ids = new List<Guid>();
        foreach (var item in array.EnumerateArray())
            if (item.TryGetGuid(out var id))
                ids.Add(id);
        return ids;
    }
}
