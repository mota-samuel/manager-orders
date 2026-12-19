namespace TiuDri.Communication.Responses;

public record ResponseProdutoCardapioJson(int Id, string Nome, string? Descricao, decimal Preco,
    IEnumerable<ResponseIngredienteCardapioJson> Ingredientes, IEnumerable<ResponseAdicionalCardapioJson> Adicionais, bool PrecoLivre = false);
