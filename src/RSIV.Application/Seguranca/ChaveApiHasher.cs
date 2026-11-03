using System.Security.Cryptography;
using System.Text;

namespace RSIV.Application.Seguranca;

public static class ChaveApiHasher
{
    public static string Hash(string chave) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(chave)));
}
