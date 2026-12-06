namespace TiuDri.Application.UseCases.Mesas.AtualizarPedidoCelular;

public interface IAtualizarPedidoCelularUseCase
{
    Task<ResponsePedidoCelularJson> Execute(RequestPedidoCelularJson request, string enderecoDaRequisicao);
}
