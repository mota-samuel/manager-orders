namespace TiuDri.Communication.Responses;

public record ResponseProdutoCardapioJson(int Id, string Nome, string? Descricao, decimal Preco,
    IEnumerable<ResponseItemCardapioJson> Ingredientes, IEnumerable<ResponseAdicionalCardapioJson> Adicionais);
