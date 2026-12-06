namespace TiuDri.Communication.Responses;

public record ResponseIngredienteJson(int Id, string Nome, decimal? ValorTroca, int QtdProdutos, decimal? DescontoAoTirar = null);
