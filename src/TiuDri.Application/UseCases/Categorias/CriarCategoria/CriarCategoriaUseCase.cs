namespace TiuDri.Application.UseCases.Categorias.CriarCategoria;

public class CriarCategoriaUseCase(ICategoriaRepository repositorio, IUnitOfWork unitOfWork, INotificador notificador) : ICriarCategoriaUseCase
{
    public async Task<ResponseIdJson> Execute(RequestCategoriaJson request)
    {
        new CategoriaValidator().ValidarOuLancar(request);
        var entidade = new Categoria(request.Nome!, request.Ordem, request.Ativo, request.Bebida);
        await repositorio.Adicionar(entidade);
        await unitOfWork.Commit();
        notificador.Publicar(Eventos.Cardapio);
        return new ResponseIdJson(entidade.Id);
    }
}
