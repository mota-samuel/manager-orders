namespace TiuDri.Application.UseCases.Comandas.EnviarParaCozinha;

public interface IEnviarParaCozinhaUseCase
{
    Task<ResponseComandaComImpressaoJson> Execute(int comandaId);
}
