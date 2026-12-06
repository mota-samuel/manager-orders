namespace TiuDri.Application.UseCases.Adicionais.ListarAdicionais;

public class ListarAdicionaisUseCase(IAdicionalRepository repositorio) : IListarAdicionaisUseCase
{
    public async Task<List<ResponseAdicionalJson>> Execute() =>
        (await repositorio.Listar()).OrderBy(x => x.Nome).Select(x => new ResponseAdicionalJson(x.Id, x.Nome, x.Preco, x.Ativo, x.Produtos.Count)).ToList();
}
