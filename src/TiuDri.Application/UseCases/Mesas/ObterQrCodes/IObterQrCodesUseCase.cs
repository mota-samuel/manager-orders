namespace TiuDri.Application.UseCases.Mesas.ObterQrCodes;

public interface IObterQrCodesUseCase
{
    Task<ResponseQrCodesJson> Execute(string enderecoDaRequisicao, bool novos = false);
}
