namespace TiuDri.Communication.Responses;

public record ResponseCategoriaCardapioJson(int Id, string Nome, bool Bebida, IEnumerable<ResponseProdutoCardapioJson> Produtos);
