using TiuDri.Application.UseCases.Comandas.AbrirComanda;

namespace TiuDri.Application.UseCases.Comandas.AlterarLocalComanda;

/// <summary>Troca a mesa, o tipo (mesa/balcão) ou o nome do cliente.</summary>
public class AlterarLocalComandaUseCase(
    IComandaRepository comandas, IConfiguracaoRepository configuracoes, IUnitOfWork unitOfWork, INotificador notificador)
    : IAlterarLocalComandaUseCase
{
    public async Task<ResponseComandaJson> Execute(int id, RequestAbrirComandaJson request)
    {
        new AbrirComandaValidator().ValidarOuLancar(request);
        var comanda = await comandas.PorId(id) ?? throw new NotFoundException(MensagensDeErro.COMANDA_NAO_ENCONTRADA);
        (await configuracoes.Obter()).ValidarLocal(request.Tipo.ParaDominio(), request.Mesa);

        comanda.AlterarLocal(request.Tipo.ParaDominio(), request.Mesa, request.Cliente);
        await unitOfWork.Commit();
        notificador.Publicar(Eventos.Comandas);
        return comanda.ParaResposta();
    }
}
