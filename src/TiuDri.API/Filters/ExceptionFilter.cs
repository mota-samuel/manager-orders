using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using TiuDri.Communication.Responses;
using TiuDri.Exception;
using TiuDri.Exception.ExceptionBase;

namespace TiuDri.API.Filters;

/// <summary>Converte as exceções do sistema em respostas HTTP com mensagens para a tela.</summary>
public class ExceptionFilter(ILogger<ExceptionFilter> log) : IExceptionFilter
{
    public void OnException(ExceptionContext context)
    {
        if (context.Exception is TiuDriException ex)
            TratarExcecaoDoProjeto(context, ex);
        else
            TratarErroDesconhecido(context);
        context.ExceptionHandled = true;
    }

    private static void TratarExcecaoDoProjeto(ExceptionContext context, TiuDriException ex)
    {
        context.HttpContext.Response.StatusCode = ex.StatusCode;
        context.Result = new ObjectResult(new ResponseErrorJson(ex.ObterErros())) { StatusCode = ex.StatusCode };
    }

    private void TratarErroDesconhecido(ExceptionContext context)
    {
        log.LogError(context.Exception, "Erro não tratado em {Caminho}", context.HttpContext.Request.Path);
        context.HttpContext.Response.StatusCode = StatusCodes.Status500InternalServerError;
        context.Result = new ObjectResult(new ResponseErrorJson(MensagensDeErro.ERRO_DESCONHECIDO))
        {
            StatusCode = StatusCodes.Status500InternalServerError,
        };
    }
}
