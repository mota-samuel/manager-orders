namespace TiuDri.Application.UseCases.Comandas.ObterComanda;

public interface IObterComandaUseCase
{
    Task<ResponseComandaJson> Execute(int id);
}
