using Microsoft.AspNetCore.Mvc;
using TiuDri.API.Seguranca;
using TiuDri.Application.UseCases.Mesas.AtenderChamado;
using TiuDri.Application.UseCases.Mesas.AtualizarPedidoCelular;
using TiuDri.Application.UseCases.Mesas.ChamarAtendente;
using TiuDri.Application.UseCases.Mesas.FazerPedidoCliente;
using TiuDri.Application.UseCases.Mesas.ObterMesaCliente;
using TiuDri.Application.UseCases.Mesas.ObterPedidoCelular;
using TiuDri.Application.UseCases.Mesas.ObterQrCodes;
using TiuDri.Communication.Requests;

namespace TiuDri.API.Controllers;

/// <summary>Equipe: configurar o pedido pelo celular, imprimir os QR Codes e atender chamados.</summary>
[ApiController]
[Route("api")]
public class MesasController : ControllerBase
{
    [SoGerente]
    [HttpGet("config/pedido-celular")]
    public async Task<IActionResult> Obter([FromServices] IObterPedidoCelularUseCase useCase) =>
        Ok(await useCase.Execute(AcessoLocal.Endereco(Request)));

    [SoGerente]
    [HttpPut("config/pedido-celular")]
    public async Task<IActionResult> Atualizar([FromServices] IAtualizarPedidoCelularUseCase useCase,
        [FromBody] RequestPedidoCelularJson request) => Ok(await useCase.Execute(request, AcessoLocal.Endereco(Request)));

    [SoGerente]
    [HttpGet("mesas/qrcodes")]
    public async Task<IActionResult> QrCodes([FromServices] IObterQrCodesUseCase useCase) =>
        Ok(await useCase.Execute(AcessoLocal.Endereco(Request)));

    /// <summary>Troca os códigos de todas as mesas: os cartões impressos antes param de funcionar.</summary>
    [SoGerente]
    [HttpPost("mesas/qrcodes/novos")]
    public async Task<IActionResult> NovosQrCodes([FromServices] IObterQrCodesUseCase useCase) =>
        Ok(await useCase.Execute(AcessoLocal.Endereco(Request), novos: true));

    [HttpPost("chamados/{id:int}/atender")]
    public async Task<IActionResult> Atender([FromServices] IAtenderChamadoUseCase useCase, int id)
    {
        await useCase.Execute(id);
        return NoContent();
    }
}

/// <summary>Cliente na mesa (sem cadastro de aparelho): vale o código da mesa que veio no QR Code.</summary>
[ApiController]
[Route("api/publico/mesas/{mesa:int}/{token}")]
public class MesaClienteController : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> Obter([FromServices] IObterMesaClienteUseCase useCase, int mesa, string token) =>
        Ok(await useCase.Execute(mesa, token));

    [HttpPost("pedido")]
    public async Task<IActionResult> Pedir([FromServices] IFazerPedidoClienteUseCase useCase, int mesa, string token,
        [FromBody] RequestPedidoClienteJson request) => Ok(await useCase.Execute(mesa, token, request));

    [HttpPost("chamar")]
    public async Task<IActionResult> Chamar([FromServices] IChamarAtendenteUseCase useCase, int mesa, string token,
        [FromBody] RequestChamarJson request)
    {
        await useCase.Execute(mesa, token, request);
        return NoContent();
    }
}
