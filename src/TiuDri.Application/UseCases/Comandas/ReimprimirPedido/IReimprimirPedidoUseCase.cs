namespace TiuDri.Application.UseCases.Comandas.ReimprimirPedido;

public interface IReimprimirPedidoUseCase
{
    Task<ResponseSoImpressaoJson> Execute(int comandaId);
}
