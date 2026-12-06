using TiuDri.API.Seguranca;
using TiuDri.Application.UseCases.Configuracoes.ObterAcessoRede;
using Microsoft.AspNetCore.Mvc;
using TiuDri.Communication.Requests;
using TiuDri.Application.UseCases.Configuracoes.AtualizarConfiguracao;
using TiuDri.Application.UseCases.Configuracoes.ObterConfiguracao;

namespace TiuDri.API.Controllers;

[ApiController]
[SoGerente]
[Route("api/config")]
public class ConfiguracoesController : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> Obter([FromServices] IObterConfiguracaoUseCase useCase) => Ok(await useCase.Execute());

    /// <summary>Endereços para abrir o sistema nos celulares da equipe (http://tiudri.local e o IP de reserva).</summary>
    [HttpGet("rede")]
    public IActionResult Rede([FromServices] IObterAcessoRedeUseCase useCase) => Ok(useCase.Execute());

    [HttpPut]
    public async Task<IActionResult> Atualizar([FromServices] IAtualizarConfiguracaoUseCase useCase,
        [FromBody] RequestConfiguracaoJson request) => Ok(await useCase.Execute(request));
}
