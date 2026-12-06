namespace TiuDri.Application.UseCases.Impressoras.AtualizarImpressora;

public interface IAtualizarImpressoraUseCase
{
    Task<ResponseImpressoraJson> Execute(int id, RequestImpressoraJson request);
}
