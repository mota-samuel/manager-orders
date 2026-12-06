using TiuDri.API.Seguranca;
using Microsoft.AspNetCore.Mvc;
using TiuDri.Communication.Requests;
using TiuDri.Application.UseCases.Categorias.AtualizarCategoria;
using TiuDri.Application.UseCases.Categorias.CriarCategoria;
using TiuDri.Application.UseCases.Categorias.ExcluirCategoria;
using TiuDri.Application.UseCases.Categorias.ListarCategorias;

namespace TiuDri.API.Controllers;

[ApiController]
[SoGerente]
[Route("api/categorias")]
public class CategoriasController : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> Listar([FromServices] IListarCategoriasUseCase useCase) => Ok(await useCase.Execute());

    [HttpPost]
    public async Task<IActionResult> Criar([FromServices] ICriarCategoriaUseCase useCase, [FromBody] RequestCategoriaJson request) =>
        Created(string.Empty, await useCase.Execute(request));

    [HttpPut("{id:int}")]
    public async Task<IActionResult> Atualizar([FromServices] IAtualizarCategoriaUseCase useCase, int id, [FromBody] RequestCategoriaJson request)
    {
        await useCase.Execute(id, request);
        return NoContent();
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Excluir([FromServices] IExcluirCategoriaUseCase useCase, int id)
    {
        await useCase.Execute(id);
        return NoContent();
    }
}
