using Microsoft.EntityFrameworkCore;
using TiuDri.Web.Data;
using TiuDri.Web.Domain;

namespace TiuDri.Web.Infra;

/// <summary>
/// "Login" por aparelho: no primeiro acesso a pessoa informa o nome e o aparelho
/// recebe um código guardado num cookie. Nas próximas visitas ela já é reconhecida.
/// </summary>
public static class Dispositivos
{
    public const string Cookie = "tiudri_aparelho";
    private const string ChaveItem = "dispositivo";

    public static Dispositivo Atual(this HttpContext ctx) =>
        (Dispositivo)(ctx.Items[ChaveItem] ?? throw new InvalidOperationException("Aparelho não identificado."));

    public static void GravarCookie(HttpContext ctx, string token) =>
        ctx.Response.Cookies.Append(Cookie, token, new CookieOptions
        {
            HttpOnly = true,
            SameSite = SameSiteMode.Lax,
            Expires = DateTimeOffset.UtcNow.AddYears(5),
            IsEssential = true,
        });

    /// <summary>Exige aparelho identificado em toda rota /api, exceto o cadastro.</summary>
    public static IApplicationBuilder UseIdentificacaoDeAparelho(this IApplicationBuilder app) =>
        app.Use(async (ctx, next) =>
        {
            var caminho = ctx.Request.Path;
            if (!caminho.StartsWithSegments("/api") || caminho.StartsWithSegments("/api/registrar"))
            {
                await next();
                return;
            }

            if (ctx.Request.Cookies.TryGetValue(Cookie, out var token) && !string.IsNullOrEmpty(token))
            {
                var db = ctx.RequestServices.GetRequiredService<AppDbContext>();
                var d = await db.Dispositivos.AsNoTracking().FirstOrDefaultAsync(x => x.Token == token);
                if (d is { Ativo: true })
                {
                    ctx.Items[ChaveItem] = d;
                    await next();
                    return;
                }
            }

            ctx.Response.StatusCode = StatusCodes.Status401Unauthorized;
            await ctx.Response.WriteAsJsonAsync(new { erro = "Aparelho não identificado. Informe seu nome." });
        });
}
