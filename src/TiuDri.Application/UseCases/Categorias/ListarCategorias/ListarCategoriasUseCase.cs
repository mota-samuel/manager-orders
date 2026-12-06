namespace TiuDri.Application.UseCases.Categorias.ListarCategorias;

public class ListarCategoriasUseCase(ICategoriaRepository repositorio) : IListarCategoriasUseCase
{
    public async Task<List<ResponseCategoriaJson>> Execute() =>
        (await repositorio.Listar()).OrderBy(x => x.Ordem).ThenBy(x => x.Nome).Select(x => new ResponseCategoriaJson(x.Id, x.Nome, x.Ordem, x.Ativo, x.Bebida, x.Produtos.Count)).ToList();
}
