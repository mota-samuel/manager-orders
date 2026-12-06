using TiuDri.Application.UseCases.Comandas.AbrirComanda;

namespace TiuDri.Application.UseCases.Comandas.AlterarLocalComanda;

/// <summary>
/// Troca a mesa, o tipo (mesa/balcão) ou o nome do cliente. Mesa de destino ocupada não é problema:
/// a mesa passa a ter mais de uma comanda. Mudou de lugar? Sai aviso na cozinha e no balcão.
/// </summary>
public class AlterarLocalComandaUseCase(
    IComandaRepository comandas, IConfiguracaoRepository configuracoes, IUnitOfWork unitOfWork, INotificador notificador,
    IImpressorDeComanda impressor)
    : IAlterarLocalComandaUseCase
{
    public async Task<ResponseComandaComImpressaoJson> Execute(int id, RequestAbrirComandaJson request)
    {
        new AbrirComandaValidator().ValidarOuLancar(request);
        var comanda = await comandas.PorId(id) ?? throw new NotFoundException(MensagensDeErro.COMANDA_NAO_ENCONTRADA);
        (await configuracoes.Obter()).ValidarLocal(request.Tipo.ParaDominio(), request.Mesa);

        var mudanca = comanda.AlterarLocal(request.Tipo.ParaDominio(), request.Mesa, request.Cliente);
        await unitOfWork.Commit();
        notificador.Publicar(Eventos.Comandas);
        var impressao = mudanca is null ? null : await impressor.TrocaDeMesa(comanda, mudanca);
        return new(comanda.ParaResposta(), impressao);
    }
}
