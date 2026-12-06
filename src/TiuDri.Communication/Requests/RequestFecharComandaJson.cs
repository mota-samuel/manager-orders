namespace TiuDri.Communication.Requests;

public record RequestFecharComandaJson(decimal Desconto, decimal TaxaServico, List<RequestPagamentoJson>? Pagamentos);
