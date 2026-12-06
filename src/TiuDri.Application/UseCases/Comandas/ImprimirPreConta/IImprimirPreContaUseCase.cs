namespace TiuDri.Application.UseCases.Comandas.ImprimirPreConta;

public interface IImprimirPreContaUseCase
{
    Task<ResponseSoImpressaoJson> Execute(int comandaId, int? pessoas = null);
}
