namespace TiuDri.Application.UseCases.Ingredientes.ListarIngredientes;

public interface IListarIngredientesUseCase
{
    Task<List<ResponseIngredienteJson>> Execute();
}
