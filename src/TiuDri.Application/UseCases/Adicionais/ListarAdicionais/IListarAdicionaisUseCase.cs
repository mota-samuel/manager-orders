namespace TiuDri.Application.UseCases.Adicionais.ListarAdicionais;

public interface IListarAdicionaisUseCase
{
    Task<List<ResponseAdicionalJson>> Execute();
}
