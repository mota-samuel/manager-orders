namespace TiuDri.Application.UseCases.Comandas.AbrirComanda;

public interface IAbrirComandaUseCase
{
    Task<ResponseComandaJson> Execute(RequestAbrirComandaJson request);
}
