namespace TiuDri.API.Seguranca;

/// <summary>Cookie que identifica o aparelho depois do primeiro acesso.</summary>
public static class CookieAparelho
{
    public const string Nome = "tiudri_aparelho";

    public static void Gravar(HttpResponse response, string token) =>
        response.Cookies.Append(Nome, token, new CookieOptions
        {
            HttpOnly = true,
            SameSite = SameSiteMode.Lax,
            Expires = DateTimeOffset.UtcNow.AddYears(5),
            IsEssential = true,
        });

    /// <summary>O token reservado do computador do caixa nunca vale vindo de cookie.</summary>
    public static string? Ler(HttpRequest request) =>
        request.Cookies.TryGetValue(Nome, out var token) && !string.IsNullOrEmpty(token)
            && token != TiuDri.Domain.Entities.Dispositivo.TokenComputadorDoCaixa ? token : null;

    public static void Apagar(HttpResponse response) => response.Cookies.Delete(Nome);
}
