namespace TiuDri.Domain.ValueObjects;

/// <summary>Adicional cobrado num item, com o preço da época do pedido (cópia, não referência).</summary>
public class ItemAdicional
{
    public string Nome { get; private set; } = "";
    public decimal Preco { get; private set; }

    private ItemAdicional() { }

    public ItemAdicional(string nome, decimal preco)
    {
        Nome = nome;
        Preco = preco;
    }
}
