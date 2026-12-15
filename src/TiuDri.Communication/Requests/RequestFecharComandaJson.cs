namespace TiuDri.Communication.Requests;

/// <param name="Imprimir">false = não imprime o comprovante (a conta já saiu impressa junto com o QR do Pix).</param>
public record RequestFecharComandaJson(decimal Desconto, decimal TaxaServico, List<RequestPagamentoJson>? Pagamentos, bool Imprimir = true);
