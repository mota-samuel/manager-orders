namespace TiuDri.Communication.Responses;

/// <summary>Resultado de uma ação que mexe na comanda e pode imprimir algo.</summary>
public record ResponseComandaComImpressaoJson(ResponseComandaJson Comanda, ResponseImpressaoJson? Impressao);
