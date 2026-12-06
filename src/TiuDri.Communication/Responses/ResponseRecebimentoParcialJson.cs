namespace TiuDri.Communication.Responses;

public record ResponseRecebimentoParcialJson(int Numero, DateTime RecebidoEm, string RecebidoPor,
    decimal Subtotal, decimal TaxaServico, decimal Desconto, decimal Total, decimal Troco);
