using Microsoft.AspNetCore.Mvc;
using TiuDri.Communication.Requests;
using TiuDri.Application.UseCases.Configuracoes.AtualizarConfiguracao;
using TiuDri.Application.UseCases.Configuracoes.ObterConfiguracao;

namespace TiuDri.API.Controllers;

[ApiController]
[Route("api/config")]
public class ConfiguracoesController : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> Obter([FromServices] IObterConfiguracaoUseCase useCase) => Ok(await useCase.Execute());

    [HttpPut]
    public async Task<IActionResult> Atualizar([FromServices] IAtualizarConfiguracaoUseCase useCase,
        [FromBody] RequestConfiguracaoJson request) => Ok(await useCase.Execute(request));
}
