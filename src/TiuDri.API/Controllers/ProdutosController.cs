using TiuDri.API.Seguranca;
using Microsoft.AspNetCore.Mvc;
using TiuDri.Communication.Requests;
using TiuDri.Application.UseCases.Produtos.AtualizarProduto;
using TiuDri.Application.UseCases.Produtos.CriarProduto;
using TiuDri.Application.UseCases.Produtos.ExcluirProduto;
using TiuDri.Application.UseCases.Produtos.ListarProdutos;

namespace TiuDri.API.Controllers;

[ApiController]
[SoGerente]
[Route("api/produtos")]
public class ProdutosController : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> Listar([FromServices] IListarProdutosUseCase useCase) => Ok(await useCase.Execute());

    [HttpPost]
    public async Task<IActionResult> Criar([FromServices] ICriarProdutoUseCase useCase, [FromBody] RequestProdutoJson request) =>
        Created(string.Empty, await useCase.Execute(request));

    [HttpPut("{id:int}")]
    public async Task<IActionResult> Atualizar([FromServices] IAtualizarProdutoUseCase useCase, int id, [FromBody] RequestProdutoJson request)
    {
        await useCase.Execute(id, request);
        return NoContent();
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Excluir([FromServices] IExcluirProdutoUseCase useCase, int id)
    {
        await useCase.Execute(id);
        return NoContent();
    }
}
