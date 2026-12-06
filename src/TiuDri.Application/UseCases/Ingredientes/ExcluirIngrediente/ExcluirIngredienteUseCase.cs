namespace TiuDri.Application.UseCases.Ingredientes.ExcluirIngrediente;

public class ExcluirIngredienteUseCase(IIngredienteRepository repositorio, IUnitOfWork unitOfWork, INotificador notificador) : IExcluirIngredienteUseCase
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
