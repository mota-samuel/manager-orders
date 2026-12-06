namespace TiuDri.Communication.Requests;

public record RequestProdutoJson(string? Nome, string? Descricao, decimal Preco, int CategoriaId, bool Ativo,
    List<int>? IngredienteIds, List<int>? AdicionalIds);
