namespace TiuDri.Application.UseCases.Dispositivos.ListarDispositivos;

public interface IListarDispositivosUseCase
{
    Task<List<ResponseDispositivoDetalheJson>> Execute();
}
