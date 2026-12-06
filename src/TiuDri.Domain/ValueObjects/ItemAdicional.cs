namespace TiuDri.Domain.ValueObjects;

/// <summary>Adicional cobrado num item, com o preço da época do pedido (cópia, não referência).</summary>
public class ItemAdicional
{
    public const int QuantidadeMaxima = 10;

    private int _quantidade;

    public string Nome { get; private set; } = "";
    /// <summary>Preço de uma unidade do adicional.</summary>
    public decimal Preco { get; private set; }
    /// <summary>Quantas unidades (ex.: 2 ovos). Itens antigos, de antes da quantidade, contam como 1.</summary>
    public int Quantidade { get => _quantidade < 1 ? 1 : _quantidade; private set => _quantidade = value; }
    public decimal Total => Preco * Quantidade;

    private ItemAdicional() { }

    public ItemAdicional(string nome, decimal preco, int quantidade = 1)
    {
        Nome = nome;
        Preco = preco;
        Quantidade = quantidade;
    }

    /// <summary>Como sai na cozinha: "Ovo" ou "2x Ovo".</summary>
    public string Texto => Quantidade > 1 ? $"{Quantidade}x {Nome}" : Nome;
}
