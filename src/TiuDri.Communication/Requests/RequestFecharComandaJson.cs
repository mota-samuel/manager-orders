namespace TiuDri.Communication.Requests;

/// <param name="Imprimir">false = não imprime o comprovante (a conta já saiu impressa junto com o QR do Pix).</param>
/// <param name="EnviarPendentes">
/// Cliente paga antes (balcão): itens ainda não enviados vão para a cozinha agora, com PAGO no cupom.
/// </param>
public record RequestFecharComandaJson(decimal Desconto, decimal TaxaServico, List<RequestPagamentoJson>? Pagamentos,
    bool Imprimir = true, bool EnviarPendentes = false);
