namespace TiuDri.Application.UseCases.Adicionais.ExcluirAdicional;

public class ExcluirAdicionalUseCase(IAdicionalRepository repositorio, IUnitOfWork unitOfWork, INotificador notificador) : IExcluirAdicionalUseCase
{
    public async Task Execute(int id)
    {
        var entidade = await repositorio.PorId(id);
        if (entidade is null) return;
        repositorio.Remover(entidade);
        await unitOfWork.Commit();
        notificador.Publicar(Eventos.Cardapio);
    }
}
