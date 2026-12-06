namespace TiuDri.Application.UseCases.Comandas.RemoverItem;

/// <summary>Remove item não enviado; cancela item já na cozinha (e imprime CANCELADO).</summary>
public class RemoverItemUseCase(
    IComandaRepository comandas, IUnitOfWork unitOfWork, IUsuarioLogado usuario, IRelogio relogio,
    IImpressorDeComanda impressor, INotificador notificador) : IRemoverItemUseCase
{
    public async Task<ResponseComandaComImpressaoJson> Execute(int comandaId, int itemId)
    {
        var comanda = await comandas.PorId(comandaId) ?? throw new NotFoundException(MensagensDeErro.COMANDA_NAO_ENCONTRADA);
        var remocao = comanda.RemoverItem(itemId, usuario.Obter().Nome, relogio.Agora);
        await unitOfWork.Commit();
        notificador.Publicar(Eventos.Comandas);

        var impressao = remocao.AvisarCozinha ? await impressor.Cancelamento(comanda, [remocao.Item]) : null;
        return new(comanda.ParaResposta(), impressao);
    }
}
