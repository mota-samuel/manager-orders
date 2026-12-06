using TiuDri.API.Seguranca;
using Microsoft.AspNetCore.Mvc;
using TiuDri.Communication.Requests;
using TiuDri.Application.UseCases.Ingredientes.AtualizarIngrediente;
using TiuDri.Application.UseCases.Ingredientes.CriarIngrediente;
using TiuDri.Application.UseCases.Ingredientes.ExcluirIngrediente;
using TiuDri.Application.UseCases.Ingredientes.ListarIngredientes;

namespace TiuDri.API.Controllers;

[ApiController]
[SoGerente]
[Route("api/ingredientes")]
public class IngredientesController : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> Listar([FromServices] IListarIngredientesUseCase useCase) => Ok(await useCase.Execute());

    [HttpPost]
    public async Task<IActionResult> Criar([FromServices] ICriarIngredienteUseCase useCase, [FromBody] RequestIngredienteJson request) =>
        Created(string.Empty, await useCase.Execute(request));

    [HttpPut("{id:int}")]
    public async Task<IActionResult> Atualizar([FromServices] IAtualizarIngredienteUseCase useCase, int id, [FromBody] RequestIngredienteJson request)
    {
        await useCase.Execute(id, request);
        return NoContent();
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Excluir([FromServices] IExcluirIngredienteUseCase useCase, int id)
    {
        await useCase.Execute(id);
        return NoContent();
    }
}
