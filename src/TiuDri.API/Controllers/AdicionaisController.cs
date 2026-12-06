using TiuDri.API.Seguranca;
using Microsoft.AspNetCore.Mvc;
using TiuDri.Communication.Requests;
using TiuDri.Application.UseCases.Adicionais.AtualizarAdicional;
using TiuDri.Application.UseCases.Adicionais.CriarAdicional;
using TiuDri.Application.UseCases.Adicionais.ExcluirAdicional;
using TiuDri.Application.UseCases.Adicionais.ListarAdicionais;

namespace TiuDri.API.Controllers;

[ApiController]
[SoGerente]
[Route("api/adicionais")]
public class AdicionaisController : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> Listar([FromServices] IListarAdicionaisUseCase useCase) => Ok(await useCase.Execute());

    [HttpPost]
    public async Task<IActionResult> Criar([FromServices] ICriarAdicionalUseCase useCase, [FromBody] RequestAdicionalJson request) =>
        Created(string.Empty, await useCase.Execute(request));

    [HttpPut("{id:int}")]
    public async Task<IActionResult> Atualizar([FromServices] IAtualizarAdicionalUseCase useCase, int id, [FromBody] RequestAdicionalJson request)
    {
        await useCase.Execute(id, request);
        return NoContent();
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Excluir([FromServices] IExcluirAdicionalUseCase useCase, int id)
    {
        await useCase.Execute(id);
        return NoContent();
    }
}
