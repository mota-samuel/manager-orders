using TiuDri.API.Seguranca;
using Microsoft.AspNetCore.Mvc;
using TiuDri.Communication.Requests;
using TiuDri.Application.UseCases.Comandas.AbrirComanda;
using TiuDri.Application.UseCases.Comandas.AdicionarItem;
using TiuDri.Application.UseCases.Comandas.AlterarLocalComanda;
using TiuDri.Application.UseCases.Comandas.CancelarComanda;
using TiuDri.Application.UseCases.Comandas.Cozinha;
using TiuDri.Application.UseCases.Comandas.DescartarComanda;
using TiuDri.Application.UseCases.Comandas.EditarItem;
using TiuDri.Application.UseCases.Comandas.EnviarParaCozinha;
using TiuDri.Application.UseCases.Comandas.FecharComanda;
using TiuDri.Application.UseCases.Comandas.ReceberItens;
using TiuDri.Application.UseCases.Comandas.ImprimirPreConta;
using TiuDri.Application.UseCases.Comandas.ObterComanda;
using TiuDri.Application.UseCases.Comandas.ObterHistorico;
using TiuDri.Application.UseCases.Comandas.ObterPainel;
using TiuDri.Application.UseCases.Comandas.ReimprimirComprovante;
using TiuDri.Application.UseCases.Comandas.ReimprimirPedido;
using TiuDri.Application.UseCases.Comandas.RemoverItem;

namespace TiuDri.API.Controllers;

[ApiController]
[Route("api")]
public class ComandasController : ControllerBase
{
    [HttpGet("painel")]
    public async Task<IActionResult> Painel([FromServices] IObterPainelUseCase useCase) => Ok(await useCase.Execute());

    /// <summary>Contas fechadas e canceladas do dia: caixa e gerente.</summary>
    [SoCaixa]
    [HttpGet("historico")]
    public async Task<IActionResult> Historico([FromServices] IObterHistoricoUseCase useCase, [FromQuery] DateOnly? data) =>
        Ok(await useCase.Execute(data));

    [HttpPost("comandas")]
    public async Task<IActionResult> Abrir([FromServices] IAbrirComandaUseCase useCase, [FromBody] RequestAbrirComandaJson request) =>
        Created(string.Empty, await useCase.Execute(request));

    [HttpGet("comandas/{id:int}")]
    public async Task<IActionResult> Obter([FromServices] IObterComandaUseCase useCase, int id) => Ok(await useCase.Execute(id));

    /// <summary>Trocar mesa, tipo (mesa/balcão) ou nome do cliente.</summary>
    [HttpPut("comandas/{id:int}")]
    public async Task<IActionResult> AlterarLocal([FromServices] IAlterarLocalComandaUseCase useCase, int id,
        [FromBody] RequestAbrirComandaJson request) => Ok(await useCase.Execute(id, request));

    /// <summary>Apaga comanda sem nenhum item (aberta por engano).</summary>
    [HttpDelete("comandas/{id:int}")]
    public async Task<IActionResult> Descartar([FromServices] IDescartarComandaUseCase useCase, int id)
    {
        await useCase.Execute(id);
        return NoContent();
    }

    [HttpPost("comandas/{id:int}/itens")]
    public async Task<IActionResult> AdicionarItem([FromServices] IAdicionarItemUseCase useCase, int id,
        [FromBody] RequestItemJson request) => Ok(await useCase.Execute(id, request));

    [HttpPut("comandas/{id:int}/itens/{itemId:int}")]
    public async Task<IActionResult> EditarItem([FromServices] IEditarItemUseCase useCase, int id, int itemId,
        [FromBody] RequestItemJson request) => Ok(await useCase.Execute(id, itemId, request));

    [HttpDelete("comandas/{id:int}/itens/{itemId:int}")]
    public async Task<IActionResult> RemoverItem([FromServices] IRemoverItemUseCase useCase, int id, int itemId) =>
        Ok(await useCase.Execute(id, itemId));

    [HttpPost("comandas/{id:int}/enviar")]
    public async Task<IActionResult> Enviar([FromServices] IEnviarParaCozinhaUseCase useCase, int id) =>
        Ok(await useCase.Execute(id));

    /// <summary>O pedido saiu da cozinha (quem pega no passa-prato marca). Vale também para conta já fechada.</summary>
    [HttpPost("comandas/{id:int}/pronto")]
    public async Task<IActionResult> Pronto([FromServices] IMarcarProntoUseCase useCase, int id) => Ok(await useCase.Execute(id));

    /// <summary>Tempo médio por lanche, fila da cozinha e previsão.</summary>
    [HttpGet("cozinha")]
    public async Task<IActionResult> Cozinha([FromServices] IObterTempoDeCozinhaUseCase useCase) => Ok(await useCase.Execute());

    [HttpPost("comandas/{id:int}/reimprimir")]
    public async Task<IActionResult> Reimprimir([FromServices] IReimprimirPedidoUseCase useCase, int id) =>
        Ok(await useCase.Execute(id));

    [HttpPost("comandas/{id:int}/preconta")]
    public async Task<IActionResult> PreConta([FromServices] IImprimirPreContaUseCase useCase, int id, [FromQuery] int? pessoas) =>
        Ok(await useCase.Execute(id, pessoas));

    [SoCaixa]
    [HttpPost("comandas/{id:int}/fechar")]
    public async Task<IActionResult> Fechar([FromServices] IFecharComandaUseCase useCase, int id,
        [FromBody] RequestFecharComandaJson request) => Ok(await useCase.Execute(id, request));

    /// <summary>Paga só os itens escolhidos; a comanda continua aberta para o resto.</summary>
    [SoCaixa]
    [HttpPost("comandas/{id:int}/receber-itens")]
    public async Task<IActionResult> ReceberItens([FromServices] IReceberItensUseCase useCase, int id,
        [FromBody] RequestReceberItensJson request) => Ok(await useCase.Execute(id, request));

    [SoCaixa]
    [HttpPost("comandas/{id:int}/comprovante")]
    public async Task<IActionResult> Comprovante([FromServices] IReimprimirComprovanteUseCase useCase, int id) =>
        Ok(await useCase.Execute(id));

    [HttpPost("comandas/{id:int}/cancelar")]
    public async Task<IActionResult> Cancelar([FromServices] ICancelarComandaUseCase useCase, int id,
        [FromBody] RequestCancelarComandaJson request) => Ok(await useCase.Execute(id, request));
}
