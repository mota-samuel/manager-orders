namespace TiuDri.Application.UseCases.Comandas.ReimprimirComprovante;

public interface IReimprimirComprovanteUseCase
{
    Task<ResponseSoImpressaoJson> Execute(int comandaId);
}
