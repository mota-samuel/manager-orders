namespace TiuDri.Application.UseCases.DestinosImpressao.ListarDestinos;

public interface IListarDestinosUseCase
{
    Task<List<ResponseDestinoImpressaoJson>> Execute();
}
