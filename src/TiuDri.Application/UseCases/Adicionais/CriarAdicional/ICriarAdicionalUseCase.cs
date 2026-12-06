namespace TiuDri.Application.UseCases.Adicionais.CriarAdicional;

public interface ICriarAdicionalUseCase
{
    Task<ResponseIdJson> Execute(RequestAdicionalJson request);
}
