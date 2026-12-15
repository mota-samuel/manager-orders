using System.Security.Cryptography;

namespace TiuDri.Application.UseCases.Dispositivos.RegistrarDispositivo;

public record ResultadoRegistroDispositivo(ResponseDispositivoJson Dispositivo, string Token);

/// <summary>Primeiro acesso no computador do caixa: guarda o nome e gera o código que identifica o aparelho dali em diante.</summary>
public class RegistrarDispositivoUseCase(IDispositivoRepository repositorio, IConfiguracaoRepository configuracoes,
    IUnitOfWork unitOfWork, IRelogio relogio)
    : IRegistrarDispositivoUseCase
{
    public async Task<ResultadoRegistroDispositivo> Execute(RequestRegistrarDispositivoJson request, string? ip, string? userAgent, bool acessoLocal = false)
    {
        new RegistrarDispositivoValidator().ValidarOuLancar(request);
        // Celulares da rede escolhem o nome numa lista de pessoas cadastradas (com PIN ou aprovação do caixa).
        // Digitar um nome qualquer só no próprio computador do caixa.
        if (!acessoLocal) throw new AcessoNegadoException(MensagensDeErro.REGISTRO_SO_NO_CAIXA);
        _ = configuracoes;

        var token = Convert.ToHexString(RandomNumberGenerator.GetBytes(24));
        var dispositivo = Dispositivo.Registrar(request.Nome!, token, ip, userAgent, relogio.Agora);
        await repositorio.Adicionar(dispositivo);
        await unitOfWork.Commit();

        return new(new ResponseDispositivoJson(dispositivo.Id, dispositivo.Nome, acessoLocal, acessoLocal, acessoLocal), token);
    }

    public Task<ResponseInfoRegistroJson> Info(bool acessoLocal) => Task.FromResult(new ResponseInfoRegistroJson(false));
}
