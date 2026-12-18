using Microsoft.AspNetCore.Mvc;
using TiuDri.API.Seguranca;
using TiuDri.Application.UseCases.Acesso;
using TiuDri.Communication.Requests;
using TiuDri.Communication.Responses;

namespace TiuDri.API.Controllers;

/// <summary>
/// Entrada num aparelho novo: escolhe o nome; caixa e gerente digitam o PIN, a equipe espera aprovação.
/// As rotas /api/acesso funcionam sem aparelho identificado; /api/acessos (aprovar) é de quem entrou como caixa ou gerente.
/// </summary>
[ApiController]
[Route("api")]
public class AcessoController : ControllerBase
{
    [HttpGet("acesso")]
    [ProducesResponseType<ResponseInfoAcessoJson>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Info([FromServices] IInfoAcessoUseCase useCase) =>
        Ok(await useCase.Execute(AcessoLocal.Eh(HttpContext)));

    [HttpPost("acesso/entrar")]
    [ProducesResponseType<ResponseSituacaoAcessoJson>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Entrar([FromServices] IEntrarUseCase useCase, [FromBody] RequestEntrarJson request)
    {
        var ip = HttpContext.Connection.RemoteIpAddress?.MapToIPv4().ToString();
        var r = await useCase.Execute(request, CookieAparelho.Ler(Request), ip, Request.Headers.UserAgent.ToString(), AcessoLocal.Eh(HttpContext));
        CookieAparelho.Gravar(Response, r.Token);
        return Ok(r.Situacao);
    }

    /// <summary>Primeira instalação: cadastra o primeiro gerente (com PIN) no computador do caixa e já entra.</summary>
    [HttpPost("acesso/primeiro-gerente")]
    [ProducesResponseType<ResponseSituacaoAcessoJson>(StatusCodes.Status200OK)]
    public async Task<IActionResult> PrimeiroGerente([FromServices] IPrimeiroGerenteUseCase useCase, [FromBody] RequestPessoaJson request)
    {
        var ip = HttpContext.Connection.RemoteIpAddress?.MapToIPv4().ToString();
        var r = await useCase.Execute(request, CookieAparelho.Ler(Request), ip, Request.Headers.UserAgent.ToString(), AcessoLocal.Eh(HttpContext));
        CookieAparelho.Gravar(Response, r.Token);
        return Ok(r.Situacao);
    }

    /// <summary>O aparelho esperando aprovação pergunta aqui de tempos em tempos.</summary>
    [HttpGet("acesso/situacao")]
    [ProducesResponseType<ResponseSituacaoAcessoJson>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Situacao([FromServices] ISituacaoAcessoUseCase useCase) =>
        Ok(await useCase.Execute(CookieAparelho.Ler(Request)));

    [HttpPost("acesso/sair")]
    public async Task<IActionResult> Sair([FromServices] ISairUseCase useCase)
    {
        await useCase.Execute(CookieAparelho.Ler(Request));
        CookieAparelho.Apagar(Response);
        return NoContent();
    }

    [SoCaixa]
    [HttpGet("acessos/pendentes")]
    public async Task<IActionResult> Pendentes([FromServices] IListarPedidosAcessoUseCase useCase) => Ok(await useCase.Execute());

    [SoCaixa]
    [HttpPost("acessos/{id:int}/aprovar")]
    public async Task<IActionResult> Aprovar([FromServices] IResponderPedidoAcessoUseCase useCase, int id)
    {
        await useCase.Execute(id, aprovar: true);
        return NoContent();
    }

    [SoCaixa]
    [HttpPost("acessos/{id:int}/recusar")]
    public async Task<IActionResult> Recusar([FromServices] IResponderPedidoAcessoUseCase useCase, int id)
    {
        await useCase.Execute(id, aprovar: false);
        return NoContent();
    }
}
