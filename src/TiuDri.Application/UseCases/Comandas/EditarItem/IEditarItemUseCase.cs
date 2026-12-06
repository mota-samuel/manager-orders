namespace TiuDri.Application.UseCases.Comandas.EditarItem;

public interface IEditarItemUseCase
{
    Task<ResponseComandaComImpressaoJson> Execute(int comandaId, int itemId, RequestItemJson request);
}
