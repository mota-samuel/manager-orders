namespace TiuDri.Application.UseCases.Produtos.CriarProduto;

public class CriarProdutoUseCase(
    IProdutoRepository produtos, ICategoriaRepository categorias, IIngredienteRepository ingredientes,
    IAdicionalRepository adicionais, IUnitOfWork unitOfWork, INotificador notificador) : ICriarProdutoUseCase
{
    public async Task<ResponseIdJson> Execute(RequestProdutoJson request)
    {
        new ProdutoValidator().ValidarOuLancar(request);
        if (!await categorias.Existe(request.CategoriaId)) throw new RegraDeNegocioException(MensagensDeErro.CATEGORIA_OBRIGATORIA);

        var produto = new Produto(request.Nome!, request.Descricao, request.Preco, request.CategoriaId, request.Ativo, request.PrecoLivre);
        produto.DefinirIngredientes(await ComposicaoDoProduto.Montar(request, ingredientes));
        produto.DefinirAdicionais(await adicionais.PorIds(request.AdicionalIds ?? []));
        await produtos.Adicionar(produto);
        await unitOfWork.Commit();
        notificador.Publicar(Eventos.Cardapio);
        return new ResponseIdJson(produto.Id);
    }
}
