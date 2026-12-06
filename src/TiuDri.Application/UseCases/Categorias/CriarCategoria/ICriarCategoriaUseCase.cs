namespace TiuDri.Application.UseCases.Categorias.CriarCategoria;

public interface ICriarCategoriaUseCase
{
    Task<ResponseIdJson> Execute(RequestCategoriaJson request);
}
