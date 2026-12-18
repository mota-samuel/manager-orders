using Microsoft.AspNetCore.Mvc;
using TiuDri.API.Seguranca;
using TiuDri.Communication.Requests;
using TiuDri.Communication.Responses;
using TiuDri.Application.UseCases.Dispositivos.AtualizarDispositivo;
using TiuDri.Application.UseCases.Dispositivos.ListarDispositivos;
using TiuDri.Application.UseCases.Dispositivos.ObterDispositivoAtual;
using TiuDri.Application.UseCases.Dispositivos.RemoverDispositivo;

namespace TiuDri.API.Controllers;

[ApiController]
[Route("api")]
public class DispositivosController : ControllerBase
{
    [HttpGet("eu")]
    [ProducesResponseType<ResponseDispositivoJson>(StatusCodes.Status200OK)]
    public IActionResult Eu([FromServices] IObterDispositivoAtualUseCase useCase) => Ok(useCase.Execute());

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
