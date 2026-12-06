namespace TiuDri.Application.UseCases.Categorias.ListarCategorias;

public interface IListarCategoriasUseCase
{
    Task<List<ResponseCategoriaJson>> Execute();
}
