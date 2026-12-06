namespace TiuDri.Communication.Requests;

/// <summary>Pagamento só dos itens escolhidos; taxa e desconto valem para esses itens.</summary>
public record RequestReceberItensJson(List<int>? ItemIds, decimal Desconto, decimal TaxaServico, List<RequestPagamentoJson>? Pagamentos);
