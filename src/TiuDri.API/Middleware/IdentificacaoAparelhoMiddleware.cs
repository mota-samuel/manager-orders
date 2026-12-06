using TiuDri.API.Seguranca;
using TiuDri.Communication.Responses;
using TiuDri.Domain.Repositories;
using TiuDri.Domain.Services.UsuarioLogado;
using TiuDri.Exception;

namespace TiuDri.API.Middleware;

/// <summary>
/// "Login" por aparelho: toda rota /api (menos o cadastro) exige o cookie do aparelho.
/// O aparelho encontrado fica disponível para os casos de uso via <see cref="IUsuarioLogado"/>.
/// </summary>
public class IdentificacaoAparelhoMiddleware(RequestDelegate next)
{
    private static readonly PathString Api = "/api";
    private static readonly PathString Registrar = "/api/registrar";

    public async Task InvokeAsync(HttpContext ctx, IDispositivoRepository dispositivos, IUsuarioLogado usuario)
    {
        if (!ctx.Request.Path.StartsWithSegments(Api) || ctx.Request.Path.StartsWithSegments(Registrar))
        {
            await next(ctx);
            return;
        }

        if (ctx.Request.Cookies.TryGetValue(CookieAparelho.Nome, out var token) && !string.IsNullOrEmpty(token)
            && await dispositivos.PorToken(token) is { Ativo: true } dispositivo)
        {
            ((UsuarioLogado)usuario).Definir(dispositivo);
            await next(ctx);
            return;
        }

        ctx.Response.StatusCode = StatusCodes.Status401Unauthorized;
        await ctx.Response.WriteAsJsonAsync(new ResponseErrorJson(MensagensDeErro.APARELHO_NAO_IDENTIFICADO));
    }
}
