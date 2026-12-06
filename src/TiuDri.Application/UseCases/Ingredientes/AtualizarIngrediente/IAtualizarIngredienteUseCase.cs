namespace TiuDri.Application.UseCases.Ingredientes.AtualizarIngrediente;

public interface IAtualizarIngredienteUseCase
{
    Task Execute(int id, RequestIngredienteJson request);
}
