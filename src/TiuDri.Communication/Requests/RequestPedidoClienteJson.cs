namespace TiuDri.Communication.Requests;

/// <summary>Pedido feito pelo cliente no celular (QR Code da mesa).</summary>
public record RequestPedidoClienteJson(string? Nome, List<RequestItemClienteJson>? Itens);
