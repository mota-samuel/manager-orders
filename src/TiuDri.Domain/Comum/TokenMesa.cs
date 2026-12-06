using System.Security.Cryptography;
using System.Text;

namespace TiuDri.Domain.Comum;

/// <summary>
/// Código secreto de cada mesa, que vai no QR Code. Sem ele não dá para pedir em nome de outra mesa
/// trocando o número no endereço. Sai da chave da loja: gerar uma chave nova invalida todos os cartões.
/// </summary>
public static class TokenMesa
{
    public static string Gerar(string chave, int mesa)
    {
        var hash = HMACSHA256.HashData(Encoding.UTF8.GetBytes(chave), Encoding.UTF8.GetBytes($"mesa:{mesa}"));
        return Convert.ToHexString(hash, 0, 6).ToLowerInvariant();
    }

    public static bool Valido(string chave, int mesa, string? token) =>
        token is { Length: 12 } && CryptographicOperations.FixedTimeEquals(
            Encoding.ASCII.GetBytes(Gerar(chave, mesa)), Encoding.ASCII.GetBytes(token.ToLowerInvariant()));

    public static string NovaChave() => Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
}
