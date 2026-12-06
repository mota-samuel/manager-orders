namespace TiuDri.Application.UseCases.Dispositivos.AtualizarDispositivo;

public interface IAtualizarDispositivoUseCase
{
    Task Execute(int id, RequestAtualizarDispositivoJson request);
}
