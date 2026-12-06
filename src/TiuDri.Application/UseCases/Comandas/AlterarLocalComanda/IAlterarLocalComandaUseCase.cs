namespace TiuDri.Application.UseCases.Comandas.AlterarLocalComanda;

public interface IAlterarLocalComandaUseCase
{
    Task<ResponseComandaJson> Execute(int id, RequestAbrirComandaJson request);
}
