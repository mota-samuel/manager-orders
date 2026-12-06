namespace TiuDri.Application.UseCases.Configuracoes.AtualizarConfiguracao;

public interface IAtualizarConfiguracaoUseCase
{
    Task<ResponseConfiguracaoJson> Execute(RequestConfiguracaoJson request);
}
