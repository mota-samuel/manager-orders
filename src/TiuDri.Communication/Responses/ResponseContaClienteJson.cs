namespace TiuDri.Communication.Responses;

public record ResponseContaClienteJson(IEnumerable<ResponseItemContaClienteJson> Itens, decimal Total, decimal JaPago, decimal Restante);
