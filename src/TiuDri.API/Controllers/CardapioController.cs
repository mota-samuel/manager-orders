using Microsoft.AspNetCore.Mvc;
using TiuDri.Application.UseCases.Cardapio.ObterCardapio;

namespace TiuDri.API.Controllers;

[ApiController]
[Route("api/cardapio")]
public class CardapioController : ControllerBase
{
    /// <summary>Cardápio da tela de pedidos (só o que está ativo).</summary>
    [HttpGet]
    public async Task<IActionResult> Obter([FromServices] IObterCardapioUseCase useCase) => Ok(await useCase.Execute());
}
