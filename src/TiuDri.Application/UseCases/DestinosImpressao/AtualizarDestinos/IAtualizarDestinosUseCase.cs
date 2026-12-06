namespace TiuDri.Application.UseCases.DestinosImpressao.AtualizarDestinos;

public interface IAtualizarDestinosUseCase
{
    Task Execute(IReadOnlyList<RequestDestinoImpressaoJson> request);
}
