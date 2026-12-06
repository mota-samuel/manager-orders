namespace TiuDri.Application.UseCases.Categorias.ExcluirCategoria;

public class ExcluirCategoriaUseCase(ICategoriaRepository repositorio, IUnitOfWork unitOfWork, INotificador notificador) : IExcluirCategoriaUseCase
{
    public async Task Execute(int id)
    {
        var entidade = await repositorio.PorId(id);
        if (entidade is null) return;
        if (await repositorio.PossuiProdutos(id)) throw new RegraDeNegocioException(MensagensDeErro.CATEGORIA_COM_PRODUTOS);
        repositorio.Remover(entidade);
        await unitOfWork.Commit();
        notificador.Publicar(Eventos.Cardapio);
    }
}
