namespace TiuDri.Application.UseCases.Dispositivos.RegistrarDispositivo;

public interface IRegistrarDispositivoUseCase
{
    Task<ResultadoRegistroDispositivo> Execute(RequestRegistrarDispositivoJson request, string? ip, string? userAgent, bool acessoLocal = false);
    /// <summary>Se a tela de primeiro acesso precisa pedir o código da equipe.</summary>
    Task<ResponseInfoRegistroJson> Info(bool acessoLocal);
}
