using TiuDri.Application.UseCases.Comandas.AbrirComanda;

namespace TiuDri.Application.UseCases.Comandas.AlterarLocalComanda;

/// <summary>
/// Troca a mesa, o tipo (mesa/balcão) ou o nome do cliente. Mesa de destino ocupada não é problema:
/// a mesa passa a ter mais de uma comanda. Mudou de lugar? Sai aviso na cozinha e no balcão.
/// Mudou só comer aqui/levar/retirada? Sai aviso na cozinha, se já tiver item lá.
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

        var mudanca = comanda.AlterarLocal(request.Tipo.ParaDominio(), request.Mesa, request.Cliente, request.Consumo.ParaDominio());
        await unitOfWork.Commit();
        notificador.Publicar(Eventos.Comandas);
        // Só a forma de consumo mudou e nada foi para a cozinha ainda: não há o que avisar.
        var avisar = mudanca is not null && (mudanca.MudouLugar || comanda.ItensEnviados.Any());
        var impressao = avisar ? await impressor.TrocaDeMesa(comanda, mudanca!) : null;
        return new(comanda.ParaResposta(), impressao);
    }
}
