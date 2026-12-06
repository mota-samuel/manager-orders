namespace TiuDri.Communication.Responses;

/// <param name="Preco">Preço de uma unidade (da época do pedido).</param>
/// <param name="Quantidade">Quantas unidades (ex.: 2 ovos).</param>
public record ResponseAdicionalDoItemJson(string Nome, decimal Preco, int Quantidade = 1);
