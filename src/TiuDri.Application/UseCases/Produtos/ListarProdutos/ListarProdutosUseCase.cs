namespace TiuDri.Application.UseCases.Produtos.ListarProdutos;

public class ListarProdutosUseCase(IProdutoRepository repositorio) : IListarProdutosUseCase
{
    public async Task<List<ResponseProdutoJson>> Execute() =>
        (await repositorio.Listar())
            .OrderBy(p => p.Categoria!.Ordem).ThenBy(p => p.Categoria!.Nome).ThenBy(p => p.Nome)
            .Select(p => new ResponseProdutoJson(p.Id, p.Nome, p.Descricao, p.Preco, p.CategoriaId, p.Categoria!.Nome, p.Ativo,
                p.Ingredientes.Select(i => i.Id).ToList(), p.Adicionais.Select(a => a.Id).ToList()))
            .ToList();
}
