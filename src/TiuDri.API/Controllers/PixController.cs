using Microsoft.AspNetCore.Mvc;
using TiuDri.API.Seguranca;
using TiuDri.Application.UseCases.Pix;
using TiuDri.Communication.Requests;

namespace TiuDri.API.Controllers;

[ApiController]
[Route("api")]
public class PixController : ControllerBase
{
    [SoGerente]
    [HttpGet("config/pix")]
    public async Task<IActionResult> Obter([FromServices] IObterPixUseCase useCase) => Ok(await useCase.Execute());

    [SoGerente]
    [HttpPut("config/pix")]
    public async Task<IActionResult> Atualizar([FromServices] IAtualizarPixUseCase useCase, [FromBody] RequestPixJson request) =>
        Ok(await useCase.Execute(request));

    /// <summary>QR Code do Pix com o valor (tela de fechamento).</summary>
    [SoCaixa]
    [HttpGet("pix")]
    public async Task<IActionResult> Cobranca([FromServices] IGerarCobrancaPixUseCase useCase, [FromQuery] decimal valor, [FromQuery] int? comanda) =>
        Ok(await useCase.Execute(valor, comanda));

    /// <summary>Pagamento com Pix no fechamento: imprime a conta com o QR e devolve o QR para a tela.</summary>
    [SoCaixa]
    [HttpPost("comandas/{id:int}/pix")]
    public async Task<IActionResult> Imprimir([FromServices] IImprimirCobrancaPixUseCase useCase, int id, [FromBody] RequestCobrancaPixJson request) =>
        Ok(await useCase.Execute(id, request));
}
