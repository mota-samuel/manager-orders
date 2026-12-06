using Microsoft.AspNetCore.Mvc;
using TiuDri.API.Seguranca;
using TiuDri.Communication.Requests;
using TiuDri.Communication.Responses;
using TiuDri.Application.UseCases.Dispositivos.AtualizarDispositivo;
using TiuDri.Application.UseCases.Dispositivos.ListarDispositivos;
using TiuDri.Application.UseCases.Dispositivos.ObterDispositivoAtual;
using TiuDri.Application.UseCases.Dispositivos.RegistrarDispositivo;
using TiuDri.Application.UseCases.Dispositivos.RemoverDispositivo;

namespace TiuDri.API.Controllers;

[ApiController]
[Route("api")]
public class DispositivosController : ControllerBase
{
    [HttpGet("eu")]
    [ProducesResponseType<ResponseDispositivoJson>(StatusCodes.Status200OK)]
    public IActionResult Eu([FromServices] IObterDispositivoAtualUseCase useCase) => Ok(useCase.Execute());

    /// <summary>A tela de primeiro acesso pergunta se precisa do código da equipe.</summary>
    [HttpGet("registrar")]
    public async Task<IActionResult> InfoRegistro([FromServices] IRegistrarDispositivoUseCase useCase) =>
        Ok(await useCase.Info(AcessoLocal.Eh(HttpContext)));

    [HttpPost("registrar")]
    [ProducesResponseType<ResponseDispositivoJson>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Registrar([FromServices] IRegistrarDispositivoUseCase useCase,
        [FromBody] RequestRegistrarDispositivoJson request)
    {
        var ip = HttpContext.Connection.RemoteIpAddress?.MapToIPv4().ToString();
        var resultado = await useCase.Execute(request, ip, Request.Headers.UserAgent.ToString(), AcessoLocal.Eh(HttpContext));
        CookieAparelho.Gravar(Response, resultado.Token);
        return Ok(resultado.Dispositivo);
    }

    [SoGerente]
    [HttpGet("dispositivos")]
    public async Task<IActionResult> Listar([FromServices] IListarDispositivosUseCase useCase) => Ok(await useCase.Execute());

    [SoGerente]
    [HttpPut("dispositivos/{id:int}")]
    public async Task<IActionResult> Atualizar([FromServices] IAtualizarDispositivoUseCase useCase, int id,
        [FromBody] RequestAtualizarDispositivoJson request)
    {
        await useCase.Execute(id, request);
        return NoContent();
    }

    [SoGerente]
    [HttpDelete("dispositivos/{id:int}")]
    public async Task<IActionResult> Remover([FromServices] IRemoverDispositivoUseCase useCase, int id)
    {
        await useCase.Execute(id);
        return NoContent();
    }
}
