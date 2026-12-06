namespace TiuDri.Application.UseCases.Produtos.CriarProduto;

public interface ICriarProdutoUseCase
{
    Task<ResponseIdJson> Execute(RequestProdutoJson request);
}
