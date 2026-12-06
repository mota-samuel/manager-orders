namespace TiuDri.Application.UseCases.Categorias.AtualizarCategoria;

public interface IAtualizarCategoriaUseCase
{
    Task Execute(int id, RequestCategoriaJson request);
}
