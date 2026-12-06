using TiuDri.Exception;
using TiuDri.Exception.ExceptionBase;

namespace TiuDri.Domain.Entities;

/// <summary>
/// Ingrediente dentro de um produto, com a quantidade: o Hambúrguer Duplo leva 2 hambúrgueres,
/// e o cliente pode tirar 1 ou os 2.
/// </summary>
public class ProdutoIngrediente
{
    public const int QuantidadeMaxima = 10;

    public int ProdutoId { get; private set; }
    public int IngredienteId { get; private set; }
    public Ingrediente Ingrediente { get; private set; } = null!;
    public int Quantidade { get; private set; } = 1;

    private ProdutoIngrediente() { }

    internal ProdutoIngrediente(Ingrediente ingrediente, int quantidade)
    {
        Ingrediente = ingrediente;
        IngredienteId = ingrediente.Id;
        MudarQuantidade(quantidade);
    }

    internal void MudarQuantidade(int quantidade)
    {
        if (quantidade is < 1 or > QuantidadeMaxima)
            throw new RegraDeNegocioException(MensagensDeErro.QUANTIDADE_INGREDIENTE_INVALIDA);
        Quantidade = quantidade;
    }
}
