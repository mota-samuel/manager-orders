namespace TiuDri.Application.UseCases.Comandas.EnviarParaCozinha;

/// <summary>Envia os itens novos para a cozinha e imprime o pedido.</summary>
public class EnviarParaCozinhaUseCase(
    IComandaRepository comandas, IUnitOfWork unitOfWork, IRelogio relogio,
    IImpressorDeComanda impressor, INotificador notificador) : IEnviarParaCozinhaUseCase
{
    public async Task<ResponseComandaComImpressaoJson> Execute(int comandaId)
    {
        var comanda = await comandas.PorId(comandaId) ?? throw new NotFoundException(MensagensDeErro.COMANDA_NAO_ENCONTRADA);
        var enviados = comanda.EnviarPendentes(relogio.Agora);
        await unitOfWork.Commit();
        notificador.Publicar(Eventos.Comandas);

        return new(comanda.ParaResposta(), await impressor.Pedido(comanda, enviados));
    }
}
