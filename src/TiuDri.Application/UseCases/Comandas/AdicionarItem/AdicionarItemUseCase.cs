namespace TiuDri.Application.UseCases.Comandas.AdicionarItem;

/// <summary>Lança um item na comanda (ainda não vai para a cozinha).</summary>
public class AdicionarItemUseCase(
    IComandaRepository comandas, IProdutoRepository produtos, IUnitOfWork unitOfWork,
    IUsuarioLogado usuario, IRelogio relogio, INotificador notificador) : IAdicionarItemUseCase
{
    public async Task<ResponseComandaJson> Execute(int comandaId, RequestItemJson request)
    {
        new ItemValidator().ValidarOuLancar(request);
        var comanda = await comandas.PorId(comandaId) ?? throw new NotFoundException(MensagensDeErro.COMANDA_NAO_ENCONTRADA);
        var produto = await produtos.PorId(request.ProdutoId) ?? throw new NotFoundException(MensagensDeErro.PRODUTO_NAO_ENCONTRADO);

        comanda.AdicionarItem(produto,
            new OpcoesDoItem(request.Quantidade, request.Observacao, request.SemIngredienteIds ?? [], request.AdicionalIds ?? [], request.AjusteTroca ?? 0, request.EntregarAgora ?? false,
                request.Consumo.ParaDominio(), request.Valor),
            usuario.Obter().Nome, relogio.Agora);
        await unitOfWork.Commit();
        notificador.Publicar(Eventos.Comandas);
        return comanda.ParaResposta();
    }
}
