namespace TiuDri.Application.UseCases.Impressoras.ListarImpressoras;

public interface IListarImpressorasUseCase
{
    Task<List<ResponseImpressoraJson>> Execute();
}
