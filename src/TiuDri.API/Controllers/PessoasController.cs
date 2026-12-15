using Microsoft.AspNetCore.Mvc;
using TiuDri.API.Seguranca;
using TiuDri.Application.UseCases.Pessoas;
using TiuDri.Communication.Requests;

namespace TiuDri.API.Controllers;

/// <summary>Cadastro das pessoas da equipe (Config. → Pessoas).</summary>
[ApiController]
[Route("api/pessoas")]
[SoGerente]
public class PessoasController : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> Listar([FromServices] IListarPessoasUseCase useCase) => Ok(await useCase.Execute());

    [HttpPost]
    public async Task<IActionResult> Criar([FromServices] ISalvarPessoaUseCase useCase, [FromBody] RequestPessoaJson request) =>
        Ok(await useCase.Execute(null, request));

    [HttpPut("{id:int}")]
    public async Task<IActionResult> Atualizar([FromServices] ISalvarPessoaUseCase useCase, int id, [FromBody] RequestPessoaJson request) =>
        Ok(await useCase.Execute(id, request));

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Remover([FromServices] IRemoverPessoaUseCase useCase, int id)
    {
        await useCase.Execute(id);
        return NoContent();
    }

    /// <summary>Tira o acesso de todos os aparelhos da pessoa (no próximo uso, ela entra de novo).</summary>
    [HttpPost("{id:int}/desconectar")]
    public async Task<IActionResult> Desconectar([FromServices] IDesconectarPessoaUseCase useCase, int id) =>
        Ok(new { aparelhos = await useCase.Execute(id) });
}
