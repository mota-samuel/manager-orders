using TiuDri.API.Seguranca;
using Microsoft.AspNetCore.Mvc;
using TiuDri.Communication.Requests;
using TiuDri.Application.UseCases.DestinosImpressao.AtualizarDestinos;
using TiuDri.Application.UseCases.DestinosImpressao.ListarDestinos;
using TiuDri.Application.UseCases.Impressoras.AtualizarImpressora;
using TiuDri.Application.UseCases.Impressoras.CriarImpressora;
using TiuDri.Application.UseCases.Impressoras.ExcluirImpressora;
using TiuDri.Application.UseCases.Impressoras.ListarImpressoras;
using TiuDri.Application.UseCases.Impressoras.ListarImpressorasDoSistema;
using TiuDri.Application.UseCases.Impressoras.TestarImpressora;

namespace TiuDri.API.Controllers;

[ApiController]
[SoGerente]
[Route("api")]
public class ImpressorasController : ControllerBase
{
    [HttpGet("impressoras")]
    public async Task<IActionResult> Listar([FromServices] IListarImpressorasUseCase useCase) => Ok(await useCase.Execute());

    /// <summary>Impressoras instaladas no Windows.</summary>
    [HttpGet("impressoras/sistema")]
    public IActionResult DoSistema([FromServices] IListarImpressorasDoSistemaUseCase useCase) => Ok(useCase.Execute());

    [HttpPost("impressoras")]
    public async Task<IActionResult> Criar([FromServices] ICriarImpressoraUseCase useCase, [FromBody] RequestImpressoraJson request) =>
        Created(string.Empty, await useCase.Execute(request));

    [HttpPut("impressoras/{id:int}")]
    public async Task<IActionResult> Atualizar([FromServices] IAtualizarImpressoraUseCase useCase, int id,
        [FromBody] RequestImpressoraJson request) => Ok(await useCase.Execute(id, request));

    [HttpDelete("impressoras/{id:int}")]
    public async Task<IActionResult> Excluir([FromServices] IExcluirImpressoraUseCase useCase, int id)
    {
        await useCase.Execute(id);
        return NoContent();
    }

    [HttpPost("impressoras/{id:int}/teste")]
    public async Task<IActionResult> Testar([FromServices] ITestarImpressoraUseCase useCase, int id) => Ok(await useCase.Execute(id));

    /// <summary>Para qual impressora vai cada tipo de documento.</summary>
    [HttpGet("destinos")]
    public async Task<IActionResult> Destinos([FromServices] IListarDestinosUseCase useCase) => Ok(await useCase.Execute());

    [HttpPut("destinos")]
    public async Task<IActionResult> AtualizarDestinos([FromServices] IAtualizarDestinosUseCase useCase,
        [FromBody] List<RequestDestinoImpressaoJson> request)
    {
        await useCase.Execute(request);
        return NoContent();
    }
}
