namespace TiuDri.Communication.Responses;

public record ResponseCategoriaCardapioJson(int Id, string Nome, IEnumerable<ResponseProdutoCardapioJson> Produtos);
