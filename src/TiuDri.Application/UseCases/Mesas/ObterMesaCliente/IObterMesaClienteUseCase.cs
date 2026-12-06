namespace TiuDri.Application.UseCases.Mesas.ObterMesaCliente;

public interface IObterMesaClienteUseCase
{
    Task<ResponseMesaClienteJson> Execute(int mesa, string token);
}
