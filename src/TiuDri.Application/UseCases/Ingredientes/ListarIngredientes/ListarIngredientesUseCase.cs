namespace TiuDri.Application.UseCases.Ingredientes.ListarIngredientes;

public class ListarIngredientesUseCase(IIngredienteRepository repositorio) : IListarIngredientesUseCase
{
    public async Task<List<ResponseIngredienteJson>> Execute() =>
        (await repositorio.Listar()).OrderBy(x => x.Nome).Select(x => new ResponseIngredienteJson(x.Id, x.Nome, x.ValorTroca, x.Produtos.Count, x.DescontoAoTirar)).ToList();
}
