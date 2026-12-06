namespace TiuDri.Application.UseCases.Produtos.ListarProdutos;

public interface IListarProdutosUseCase
{
    Task<List<ResponseProdutoJson>> Execute();
}
