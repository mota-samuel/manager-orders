using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using TiuDri.Communication.Responses;
using TiuDri.Domain.Services.UsuarioLogado;
using TiuDri.Exception;

namespace TiuDri.API.Seguranca;

/// <summary>
/// Rota só para o gerente: o computador do caixa ou um aparelho que o caixa marcou como gerente.
/// Os demais aparelhos (garçons) ficam só com a tela de pedidos.
/// </summary>
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method)]
public class SoGerenteAttribute : Attribute, IAuthorizationFilter
{
    public void OnAuthorization(AuthorizationFilterContext ctx)
    {
        if (ctx.ActionDescriptor.EndpointMetadata.OfType<LiberadoParaEquipeAttribute>().Any()) return;
        if (ctx.HttpContext.RequestServices.GetRequiredService<IUsuarioLogado>().Gerente) return;
        ctx.Result = new ObjectResult(new ResponseErrorJson(MensagensDeErro.SO_GERENTE)) { StatusCode = StatusCodes.Status403Forbidden };
    }
}

/// <summary>Receber e fechar conta: aparelho de nível caixa ou gerente (ou o computador do sistema).</summary>
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method)]
public class SoCaixaAttribute : Attribute, IAuthorizationFilter
{
    public void OnAuthorization(AuthorizationFilterContext ctx)
    {
        if (ctx.HttpContext.RequestServices.GetRequiredService<IUsuarioLogado>().Caixa) return;
        ctx.Result = new ObjectResult(new ResponseErrorJson(MensagensDeErro.SO_CAIXA)) { StatusCode = StatusCodes.Status403Forbidden };
    }
}

/// <summary>Exceção dentro de um controlador [SoGerente]: esta rota a equipe toda usa.</summary>
[AttributeUsage(AttributeTargets.Method)]
public class LiberadoParaEquipeAttribute : Attribute;
