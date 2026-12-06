namespace TiuDri.Web.Endpoints;

public static class Comum
{
    public static IResult Erro(string mensagem, int status = 400) =>
        Results.Json(new { erro = mensagem }, statusCode: status);

    public static string? Limpar(string? s, int max = 200)
    {
        s = s?.Trim();
        if (string.IsNullOrEmpty(s)) return null;
        return s.Length > max ? s[..max] : s;
    }
}
