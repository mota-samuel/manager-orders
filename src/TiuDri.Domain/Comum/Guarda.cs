using TiuDri.Exception;
using TiuDri.Exception.ExceptionBase;

namespace TiuDri.Domain.Comum;

/// <summary>Verificações de invariantes das entidades.</summary>
internal static class Guarda
{
    public static string Texto(string? valor, int max, string mensagemObrigatorio)
    {
        var t = valor?.Trim();
        if (string.IsNullOrEmpty(t)) throw new RegraDeNegocioException(mensagemObrigatorio);
        return t.Length > max ? t[..max] : t;
    }

    public static string? TextoOpcional(string? valor, int max)
    {
        var t = valor?.Trim();
        if (string.IsNullOrEmpty(t)) return null;
        return t.Length > max ? t[..max] : t;
    }

    public static decimal Preco(decimal valor)
    {
        if (valor < 0) throw new RegraDeNegocioException(MensagensDeErro.PRECO_NEGATIVO);
        return Math.Round(valor, 2);
    }
}
