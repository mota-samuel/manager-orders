namespace TiuDri.Communication.Responses;

/// <param name="Quantidade">Quantos o produto leva (ex.: 2 hambúrgueres no Duplo).</param>
/// <param name="DescontoAoTirar">Quanto abate por unidade tirada; null = não muda o preço.</param>
public record ResponseIngredienteCardapioJson(int Id, string Nome, decimal? ValorTroca, int Quantidade = 1, decimal? DescontoAoTirar = null);
