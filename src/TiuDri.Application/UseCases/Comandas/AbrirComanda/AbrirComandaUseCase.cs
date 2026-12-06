namespace TiuDri.Application.UseCases.Comandas.AbrirComanda;

public class AbrirComandaUseCase(
    IComandaRepository comandas, IConfiguracaoRepository configuracoes, IUnitOfWork unitOfWork,
    IUsuarioLogado usuario, IRelogio relogio, INotificador notificador) : IAbrirComandaUseCase
{
    public async Task<ResponseComandaJson> Execute(RequestAbrirComandaJson request)
    {
        new AbrirComandaValidator().ValidarOuLancar(request);
        (await configuracoes.Obter()).ValidarLocal(request.Tipo.ParaDominio(), request.Mesa);

        var comanda = Comanda.Abrir(request.Tipo.ParaDominio(), request.Mesa, request.Cliente, usuario.Obter().Nome, relogio.Agora,
            request.Consumo.ParaDominio() ?? FormaConsumo.Aqui);
        await comandas.Adicionar(comanda);
        await unitOfWork.Commit();
        notificador.Publicar(Eventos.Comandas);
        return comanda.ParaResposta();
    }
}
