namespace TiuDri.Application.UseCases.Comandas.CancelarComanda;

public interface ICancelarComandaUseCase
{
    Task<ResponseComandaComImpressaoJson> Execute(int comandaId, RequestCancelarComandaJson request);
}
