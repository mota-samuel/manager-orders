namespace TiuDri.Application.UseCases.Comandas.AdicionarItem;

public interface IAdicionarItemUseCase
{
    Task<ResponseComandaJson> Execute(int comandaId, RequestItemJson request);
}
