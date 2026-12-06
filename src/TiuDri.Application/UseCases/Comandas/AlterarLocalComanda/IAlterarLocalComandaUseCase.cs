namespace TiuDri.Application.UseCases.Comandas.AlterarLocalComanda;

public interface IAlterarLocalComandaUseCase
{
    Task<ResponseComandaComImpressaoJson> Execute(int id, RequestAbrirComandaJson request);
}
