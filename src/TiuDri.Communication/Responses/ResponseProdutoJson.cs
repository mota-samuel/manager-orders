namespace TiuDri.Communication.Responses;

public record ResponseProdutoJson(int Id, string Nome, string? Descricao, decimal Preco, int CategoriaId, string Categoria, bool Ativo,
    IEnumerable<int> IngredienteIds, IEnumerable<int> AdicionalIds, IEnumerable<ResponseIngredienteDoProdutoJson> Ingredientes, bool PrecoLivre = false);

public record ResponseIngredienteDoProdutoJson(int IngredienteId, int Quantidade);
