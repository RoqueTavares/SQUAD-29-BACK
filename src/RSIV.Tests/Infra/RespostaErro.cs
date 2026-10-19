using System.Net.Http.Json;
using System.Text.Json;

namespace RSIV.Tests.Infra;

public static class RespostaErro
{
    public static async Task<JsonElement[]> LerErrosAsync(HttpResponseMessage resposta)
    {
        var corpo = await resposta.Content.ReadFromJsonAsync<JsonElement>();
        return corpo.GetProperty("erros").EnumerateArray().ToArray();
    }

    public static string? Campo(this JsonElement erro) => erro.GetProperty("campo").GetString();
    public static string? Codigo(this JsonElement erro) => erro.GetProperty("codigo").GetString();
    public static string? Mensagem(this JsonElement erro) => erro.GetProperty("mensagem").GetString();
}
