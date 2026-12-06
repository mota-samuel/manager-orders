namespace TiuDri.Application.UseCases.Mesas.ObterPedidoCelular;

public interface IObterPedidoCelularUseCase
{
    Task<ResponsePedidoCelularJson> Execute(string enderecoDaRequisicao);
}
