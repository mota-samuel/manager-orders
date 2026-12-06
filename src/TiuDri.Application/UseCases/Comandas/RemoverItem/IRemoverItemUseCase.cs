namespace TiuDri.Application.UseCases.Comandas.RemoverItem;

public interface IRemoverItemUseCase
{
    Task<ResponseComandaComImpressaoJson> Execute(int comandaId, int itemId);
}
