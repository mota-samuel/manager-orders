namespace TiuDri.Application.UseCases.Produtos.ExcluirProduto;

/// <summary>Pedidos antigos não são afetados: os itens guardam nome e preço do produto.</summary>
public class ExcluirProdutoUseCase(IProdutoRepository produtos, IUnitOfWork unitOfWork, INotificador notificador) : IExcluirProdutoUseCase
{
    public async Task Execute(int id)
    {
        var produto = await produtos.PorId(id);
        if (produto is null) return;
        produtos.Remover(produto);
        await unitOfWork.Commit();
        notificador.Publicar(Eventos.Cardapio);
    }
}
