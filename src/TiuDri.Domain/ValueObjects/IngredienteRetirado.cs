namespace TiuDri.Domain.ValueObjects;

/// <summary>
/// Ingrediente tirado de um item, copiado na hora do pedido (como nome e preço do produto).
/// <see cref="Desconto"/> é por unidade tirada; zero = tirar não muda o preço (ex.: alface).
/// </summary>
public class IngredienteRetirado
{
    public string Nome { get; private set; } = "";
    public int Quantidade { get; private set; }
    /// <summary>Quantos o produto leva (ex.: 2 no Duplo).</summary>
    public int DeTotal { get; private set; }
    public decimal Desconto { get; private set; }

    private IngredienteRetirado() { }

    public IngredienteRetirado(string nome, int quantidade, int deTotal, decimal desconto)
    {
        Nome = nome;
        Quantidade = quantidade;
        DeTotal = deTotal;
        Desconto = desconto;
    }

    public decimal ValorDesconto => Quantidade * Desconto;

    /// <summary>Como sai na cozinha: "Cebola", "Hambúrguer" (tirou todos) ou "1 de 2 Hambúrguer".</summary>
    public string Texto => Quantidade < DeTotal ? $"{Quantidade} de {DeTotal} {Nome}" : Nome;
}
