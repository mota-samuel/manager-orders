namespace TiuDri.Application.UseCases.Produtos.AtualizarProduto;

public interface IAtualizarProdutoUseCase
{
    Task Execute(int id, RequestProdutoJson request);
}
