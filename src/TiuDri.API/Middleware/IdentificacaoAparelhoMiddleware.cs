using TiuDri.API.Seguranca;
using TiuDri.Communication.Responses;
using TiuDri.Domain.Enums;
using TiuDri.Domain.Repositories;
using TiuDri.Domain.Services.Relogio;
using TiuDri.Domain.Services.UsuarioLogado;
using TiuDri.Exception;

namespace TiuDri.API.Middleware;

/// <summary>
/// "Login" por aparelho: toda rota /api (menos a entrada) exige o cookie de um aparelho ativo e aprovado.
/// O aparelho encontrado fica disponível para os casos de uso via <see cref="IUsuarioLogado"/>.
/// </summary>
public class IdentificacaoAparelhoMiddleware(RequestDelegate next)
{
    private static readonly PathString Api = "/api";
    /// <summary>Escolher o nome, digitar o PIN, esperar a aprovação, sair.</summary>
    private static readonly PathString Acesso = "/api/acesso";
    /// <summary>Rotas do cliente (QR Code da mesa): protegidas pelo código da mesa, não pelo aparelho.</summary>
    private static readonly PathString Publico = "/api/publico";
    /// <summary>O último acesso não precisa de precisão: grava no máximo uma vez a cada tanto.</summary>
    private static readonly TimeSpan IntervaloUltimoAcesso = TimeSpan.FromMinutes(5);

    public async Task InvokeAsync(HttpContext ctx, IDispositivoRepository dispositivos, IUsuarioLogado usuario, IRelogio relogio)
    {
        var caminho = ctx.Request.Path;
        if (!caminho.StartsWithSegments(Api)
            || caminho.StartsWithSegments(Acesso) || caminho.StartsWithSegments(Publico))
        {
            await next(ctx);
            return;
        }

        if (CookieAparelho.Ler(ctx.Request) is { } token
            && await dispositivos.PorToken(token) is { Ativo: true, Situacao: SituacaoAparelho.Aprovado } dispositivo
            // No computador do caixa só vale quem entrou como pessoa: o aparelho antigo "por nome"
            // (que era gerente só por estar no caixa) volta para a tela de escolher o nome e digitar o PIN.
            && !(dispositivo.PessoaId is null && AcessoLocal.Eh(ctx)))
        {
            var agora = relogio.Agora;
            if (dispositivo.UltimoAcesso is not { } ultimo || agora - ultimo > IntervaloUltimoAcesso)
                await dispositivos.MarcarAcesso(dispositivo.Id, agora);
            ((UsuarioLogado)usuario).Definir(dispositivo, AcessoLocal.Eh(ctx));
            await next(ctx);
            return;
        }

        ctx.Response.StatusCode = StatusCodes.Status401Unauthorized;
        await ctx.Response.WriteAsJsonAsync(new ResponseErrorJson(MensagensDeErro.APARELHO_NAO_IDENTIFICADO));
    }
}
