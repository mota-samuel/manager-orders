namespace TiuDri.Application.UseCases.Impressoras.CriarImpressora;

public interface ICriarImpressoraUseCase
{
    Task<ResponseImpressoraJson> Execute(RequestImpressoraJson request);
}
