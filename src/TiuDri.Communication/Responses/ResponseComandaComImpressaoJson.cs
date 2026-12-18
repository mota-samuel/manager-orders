namespace TiuDri.Communication.Responses;

/// <summary>Resultado de uma ação que mexe na comanda e pode imprimir algo.</summary>
/// <param name="ImpressaoCozinha">Fechamento com itens que ainda não tinham ido para a cozinha (cupom com PAGO).</param>
public record ResponseComandaComImpressaoJson(ResponseComandaJson Comanda, ResponseImpressaoJson? Impressao,
    ResponseImpressaoJson? ImpressaoCozinha = null);
