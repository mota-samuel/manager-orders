namespace TiuDri.Application.UseCases.Configuracoes.ObterConfiguracao;

public interface IObterConfiguracaoUseCase
{
    Task<ResponseConfiguracaoJson> Execute();
}
