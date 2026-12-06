namespace TiuDri.Application.UseCases.Produtos.CriarProduto;

/// <summary>Ingredientes do produto com a quantidade de cada um (formato novo) ou só os ids (formato antigo = 1 de cada).</summary>
internal static class ComposicaoDoProduto
{
    public static async Task<List<(Ingrediente, int)>> Montar(RequestProdutoJson request, IIngredienteRepository repositorio)
    {
        var pedidos = request.Ingredientes?.Select(i => (i.IngredienteId, i.Quantidade)).ToList()
            ?? (request.IngredienteIds ?? []).Select(id => (id, 1)).ToList();
        var encontrados = await repositorio.PorIds(pedidos.Select(p => p.Item1).Distinct());
        return pedidos.Join(encontrados, p => p.Item1, i => i.Id, (p, i) => (i, p.Item2)).ToList();
    }
}
