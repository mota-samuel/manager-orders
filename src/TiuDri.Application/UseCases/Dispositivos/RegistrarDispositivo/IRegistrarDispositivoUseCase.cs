namespace TiuDri.Application.UseCases.Dispositivos.RegistrarDispositivo;

public interface IRegistrarDispositivoUseCase
{
    Task<ResultadoRegistroDispositivo> Execute(RequestRegistrarDispositivoJson request, string? ip, string? userAgent);
}
