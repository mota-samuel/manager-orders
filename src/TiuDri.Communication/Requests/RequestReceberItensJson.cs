namespace TiuDri.Communication.Requests;

/// <summary>Pagamento só dos itens escolhidos; taxa e desconto valem para esses itens.</summary>
/// <param name="Imprimir">false = não imprime o comprovante (a conta já saiu impressa junto com o QR do Pix).</param>
public record RequestReceberItensJson(List<int>? ItemIds, decimal Desconto, decimal TaxaServico, List<RequestPagamentoJson>? Pagamentos,
    bool Imprimir = true);
