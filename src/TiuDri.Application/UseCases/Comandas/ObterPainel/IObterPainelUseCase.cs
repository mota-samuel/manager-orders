namespace TiuDri.Application.UseCases.Comandas.ObterPainel;

public interface IObterPainelUseCase
{
    Task<ResponsePainelJson> Execute();
}
