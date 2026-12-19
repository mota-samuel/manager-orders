using TiuDri.Application.UseCases.Comandas.AdicionarItem;

namespace TiuDri.Application.UseCases.Comandas.EditarItem;

/// <summary>Altera um item. Se ele já estava na cozinha, imprime um aviso de ALTERAÇÃO.</summary>
public class EditarItemUseCase(
    IComandaRepository comandas, IProdutoRepository produtos, IUnitOfWork unitOfWork,
    IImpressorDeComanda impressor, INotificador notificador) : IEditarItemUseCase
{
    public async Task<ResponseComandaComImpressaoJson> Execute(int comandaId, int itemId, RequestItemJson request)
    {
        new ItemValidator().ValidarOuLancar(request);
        var comanda = await comandas.PorId(comandaId) ?? throw new NotFoundException(MensagensDeErro.COMANDA_NAO_ENCONTRADA);
        var item = comanda.Itens.FirstOrDefault(i => i.Id == itemId) ?? throw new NotFoundException(MensagensDeErro.ITEM_NAO_ENCONTRADO);
        // O produto atual só valida as opções; nome e preço do item são mantidos.
        var produto = await produtos.PorId(item.ProdutoId) ?? throw new RegraDeNegocioException(MensagensDeErro.PRODUTO_EXCLUIDO);

        var alteracao = comanda.EditarItem(itemId, produto,
            new OpcoesDoItem(request.Quantidade, request.Observacao, request.SemIngredienteIds, request.AdicionalIds, request.AjusteTroca, request.EntregarAgora,
                request.Consumo.ParaDominio(), request.Valor));
        await unitOfWork.Commit();
        notificador.Publicar(Eventos.Comandas);

        var impressao = alteracao.AvisarCozinha ? await impressor.Alteracao(comanda, alteracao.Antes, alteracao.Depois) : null;
        return new(comanda.ParaResposta(), impressao);
    }
}
