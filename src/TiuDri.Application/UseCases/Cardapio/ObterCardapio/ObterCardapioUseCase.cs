namespace TiuDri.Application.UseCases.Cardapio.ObterCardapio;

/// <summary>Cardápio usado na tela de pedido: só categorias e produtos ativos.</summary>
public class ObterCardapioUseCase(ICategoriaRepository categorias) : IObterCardapioUseCase
{
    public async Task<List<ResponseCategoriaCardapioJson>> Execute() =>
        (await categorias.ListarCardapio())
            .OrderBy(c => c.Ordem).ThenBy(c => c.Nome)
            .Select(c => new ResponseCategoriaCardapioJson(c.Id, c.Nome, c.Bebida,
                c.Produtos.Where(p => p.Ativo).OrderBy(p => p.Nome).Select(p => new ResponseProdutoCardapioJson(
                    p.Id, p.Nome, p.Descricao, p.Preco,
                    p.Ingredientes.OrderBy(pi => pi.Ingrediente.Nome).Select(pi => new ResponseIngredienteCardapioJson(
                        pi.IngredienteId, pi.Ingrediente.Nome, pi.Ingrediente.ValorTroca, pi.Quantidade, pi.Ingrediente.DescontoAoTirar)).ToList(),
                    p.Adicionais.Where(a => a.Ativo).OrderBy(a => a.Nome)
                        .Select(a => new ResponseAdicionalCardapioJson(a.Id, a.Nome, a.Preco)).ToList(), p.PrecoLivre)).ToList()))
            .ToList();
}
