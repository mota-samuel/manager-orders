using System.Security.Cryptography;

namespace TiuDri.Application.UseCases.Dispositivos.RegistrarDispositivo;

public record ResultadoRegistroDispositivo(ResponseDispositivoJson Dispositivo, string Token);

/// <summary>Primeiro acesso: guarda o nome e gera o código que identifica o aparelho dali em diante.</summary>
public class RegistrarDispositivoUseCase(IDispositivoRepository repositorio, IConfiguracaoRepository configuracoes,
    IUnitOfWork unitOfWork, IRelogio relogio)
    : IRegistrarDispositivoUseCase
{
    public async Task<ResultadoRegistroDispositivo> Execute(RequestRegistrarDispositivoJson request, string? ip, string? userAgent, bool acessoLocal = false)
    {
        new RegistrarDispositivoValidator().ValidarOuLancar(request);
        // Clientes usam o mesmo Wi-Fi: com código definido, só a equipe cadastra aparelho (o próprio PC do caixa não precisa).
        if (!acessoLocal && !(await configuracoes.Obter()).CodigoEquipeConfere(request.CodigoEquipe))
            throw new RegraDeNegocioException(MensagensDeErro.CODIGO_EQUIPE_ERRADO);

        var token = Convert.ToHexString(RandomNumberGenerator.GetBytes(24));
        var dispositivo = Dispositivo.Registrar(request.Nome!, token, ip, userAgent, relogio.Agora);
        await repositorio.Adicionar(dispositivo);
        await unitOfWork.Commit();

        return new(new ResponseDispositivoJson(dispositivo.Id, dispositivo.Nome, acessoLocal, acessoLocal, acessoLocal), token);
    }

    public async Task<ResponseInfoRegistroJson> Info(bool acessoLocal) =>
        new(!acessoLocal && (await configuracoes.Obter()).CodigoEquipe is not null);
}
