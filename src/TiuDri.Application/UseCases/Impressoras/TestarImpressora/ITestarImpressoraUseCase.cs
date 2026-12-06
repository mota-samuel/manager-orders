namespace TiuDri.Application.UseCases.Impressoras.TestarImpressora;

public interface ITestarImpressoraUseCase
{
    Task<ResponseImpressaoJson> Execute(int id);
}
