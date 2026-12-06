namespace TiuDri.Application.UseCases.Ingredientes.CriarIngrediente;

public interface ICriarIngredienteUseCase
{
    Task<ResponseIdJson> Execute(RequestIngredienteJson request);
}
