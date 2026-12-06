namespace TiuDri.Application.UseCases.Comandas.CancelarComanda;

/// <summary>Cancela a comanda inteira; se havia itens na cozinha, imprime CANCELADO.</summary>
public class CancelarComandaUseCase(
    IComandaRepository comandas, IUnitOfWork unitOfWork, IUsuarioLogado usuario, IRelogio relogio,
    IImpressorDeComanda impressor, INotificador notificador) : ICancelarComandaUseCase
{
    public async Task<ResponseComandaComImpressaoJson> Execute(int comandaId, RequestCancelarComandaJson request)
    {
        var comanda = await comandas.PorId(comandaId) ?? throw new NotFoundException(MensagensDeErro.COMANDA_NAO_ENCONTRADA);
        var naCozinha = comanda.Cancelar(request.Motivo, usuario.Obter().Nome, relogio.Agora);
        await unitOfWork.Commit();
        notificador.Publicar(Eventos.Comandas);

        var impressao = naCozinha.Count > 0 ? await impressor.Cancelamento(comanda, naCozinha, comanda.MotivoCancelamento) : null;
        return new(comanda.ParaResposta(), impressao);
    }
}
