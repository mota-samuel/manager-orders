namespace TiuDri.Application.UseCases.Comandas.ReceberItens;

public interface IReceberItensUseCase
{
    Task<ResponseRecebimentoComImpressaoJson> Execute(int comandaId, RequestReceberItensJson request);
}
