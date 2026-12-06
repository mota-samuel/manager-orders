namespace TiuDri.Application.UseCases.Mesas.FazerPedidoCliente;

public interface IFazerPedidoClienteUseCase
{
    Task<ResponseContaClienteJson> Execute(int mesa, string token, RequestPedidoClienteJson request);
}
