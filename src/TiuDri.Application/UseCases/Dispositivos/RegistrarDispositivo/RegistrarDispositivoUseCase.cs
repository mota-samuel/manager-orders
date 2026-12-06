using System.Security.Cryptography;

namespace TiuDri.Application.UseCases.Dispositivos.RegistrarDispositivo;

public record ResultadoRegistroDispositivo(ResponseDispositivoJson Dispositivo, string Token);

/// <summary>Primeiro acesso: guarda o nome e gera o código que identifica o aparelho dali em diante.</summary>
public class RegistrarDispositivoUseCase(IDispositivoRepository repositorio, IUnitOfWork unitOfWork, IRelogio relogio)
    : IRegistrarDispositivoUseCase
{
    public async Task<ResultadoRegistroDispositivo> Execute(RequestRegistrarDispositivoJson request, string? ip, string? userAgent)
    {
        new RegistrarDispositivoValidator().ValidarOuLancar(request);

        var token = Convert.ToHexString(RandomNumberGenerator.GetBytes(24));
        var dispositivo = Dispositivo.Registrar(request.Nome!, token, ip, userAgent, relogio.Agora);
        await repositorio.Adicionar(dispositivo);
        await unitOfWork.Commit();

        return new(new ResponseDispositivoJson(dispositivo.Id, dispositivo.Nome), token);
    }
}
