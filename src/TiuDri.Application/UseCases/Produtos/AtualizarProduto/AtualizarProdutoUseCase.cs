using TiuDri.Application.UseCases.Produtos.CriarProduto;

namespace TiuDri.Application.UseCases.Produtos.AtualizarProduto;

public class AtualizarProdutoUseCase(
    IProdutoRepository produtos, ICategoriaRepository categorias, IIngredienteRepository ingredientes,
    IAdicionalRepository adicionais, IUnitOfWork unitOfWork, INotificador notificador) : IAtualizarProdutoUseCase
{
    public async Task Execute(int id, RequestProdutoJson request)
    {
        new ProdutoValidator().ValidarOuLancar(request);
        var produto = await produtos.PorId(id) ?? throw new NotFoundException(MensagensDeErro.PRODUTO_NAO_ENCONTRADO);
        if (!await categorias.Existe(request.CategoriaId)) throw new RegraDeNegocioException(MensagensDeErro.CATEGORIA_OBRIGATORIA);

        produto.Atualizar(request.Nome!, request.Descricao, request.Preco, request.CategoriaId, request.Ativo, request.PrecoLivre);
        produto.DefinirIngredientes(await ComposicaoDoProduto.Montar(request, ingredientes));
        produto.DefinirAdicionais(await adicionais.PorIds(request.AdicionalIds ?? []));
        await unitOfWork.Commit();
        notificador.Publicar(Eventos.Cardapio);
    }
}
