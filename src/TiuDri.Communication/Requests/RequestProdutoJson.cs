namespace TiuDri.Communication.Requests;

/// <summary>
/// <paramref name="Ingredientes"/>: ingredientes com quantidade (ex.: 2 hambúrgueres). Se vier nulo,
/// usa <paramref name="IngredienteIds"/> com quantidade 1 (formato antigo).
/// </summary>
public record RequestProdutoJson(string? Nome, string? Descricao, decimal Preco, int CategoriaId, bool Ativo,
    List<int>? IngredienteIds, List<int>? AdicionalIds, List<RequestIngredienteDoProdutoJson>? Ingredientes = null,
    bool PrecoLivre = false);

public record RequestIngredienteDoProdutoJson(int IngredienteId, int Quantidade = 1);
