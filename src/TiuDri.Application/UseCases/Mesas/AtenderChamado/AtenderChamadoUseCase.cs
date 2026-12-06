namespace TiuDri.Application.UseCases.Mesas.AtenderChamado;

public class AtenderChamadoUseCase(IChamadoRepository chamados, IUnitOfWork unitOfWork, IUsuarioLogado usuario,
    IRelogio relogio, INotificador notificador) : IAtenderChamadoUseCase
{
    public async Task Execute(int id)
    {
        var chamado = await chamados.PorId(id) ?? throw new NotFoundException(MensagensDeErro.CHAMADO_NAO_ENCONTRADO);
        chamado.Atender(usuario.Obter().Nome, relogio.Agora);
        await unitOfWork.Commit();
        notificador.Publicar(Eventos.Comandas);
    }
}
