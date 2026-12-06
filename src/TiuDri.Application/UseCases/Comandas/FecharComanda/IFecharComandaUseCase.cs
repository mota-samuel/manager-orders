namespace TiuDri.Application.UseCases.Comandas.FecharComanda;

public interface IFecharComandaUseCase
{
    Task<ResponseComandaComImpressaoJson> Execute(int comandaId, RequestFecharComandaJson request);
}
