namespace TiuDri.Application.UseCases.Adicionais.AtualizarAdicional;

public interface IAtualizarAdicionalUseCase
{
    Task Execute(int id, RequestAdicionalJson request);
}
