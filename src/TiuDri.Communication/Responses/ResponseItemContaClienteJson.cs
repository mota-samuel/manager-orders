namespace TiuDri.Communication.Responses;

/// <param name="Situacao">"Aguardando confirmação", "Confirmado" ou "Pago".</param>
public record ResponseItemContaClienteJson(string Nome, int Quantidade, IEnumerable<string> Detalhes, decimal Total, string Situacao);
