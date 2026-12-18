using TiuDri.API.Seguranca;
using TiuDri.Communication.Responses;
using TiuDri.Domain.Entities;
using TiuDri.Domain.Enums;
using TiuDri.Domain.Repositories;
using TiuDri.Domain.Services.Relogio;
using TiuDri.Domain.Services.UsuarioLogado;
using TiuDri.Exception;

namespace TiuDri.API.Middleware;

/// <summary>
/// "Login" por aparelho: toda rota /api (menos a entrada) exige o cookie de um aparelho ativo e aprovado.
/// O computador do sistema sem cookie entra como "Caixa".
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

        var local = AcessoLocal.Eh(ctx);
        Dispositivo? dispositivo = null;
        if (CookieAparelho.Ler(ctx.Request) is { } token && token != Dispositivo.TokenComputadorDoCaixa
            && await dispositivos.PorToken(token) is { Ativo: true, Situacao: SituacaoAparelho.Aprovado } d
            // No computador do caixa só vale quem entrou como pessoa (aparelho antigo "por nome" não conta).
            && !(local && d.PessoaId is null))
            dispositivo = d;

        // Computador do caixa sem ninguém logado: entra como "Caixa". Gerente, só escolhendo o nome e o PIN.
        if (dispositivo is null && local) dispositivo = await dispositivos.ComputadorDoCaixa(relogio.Agora);

        if (dispositivo is not null)
        {
            var agora = relogio.Agora;
            if (dispositivo.UltimoAcesso is not { } ultimo || agora - ultimo > IntervaloUltimoAcesso)
                await dispositivos.MarcarAcesso(dispositivo.Id, agora);
            ((UsuarioLogado)usuario).Definir(dispositivo, local);
            await next(ctx);
            return;
        }

        ctx.Response.StatusCode = StatusCodes.Status401Unauthorized;
        await ctx.Response.WriteAsJsonAsync(new ResponseErrorJson(MensagensDeErro.APARELHO_NAO_IDENTIFICADO));
    }
}
