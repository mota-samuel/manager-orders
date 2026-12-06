namespace TiuDri.Domain.Entities;

/// <summary>
/// Parte da conta paga antes do fechamento: o cliente escolhe os itens dele e paga só eles.
/// A comanda continua aberta para o restante (e fecha sozinha quando não sobra nada).
/// </summary>
public class RecebimentoParcial : Entidade
{
    public int ComandaId { get; private set; }
    /// <summary>1, 2, 3... dentro da comanda. Itens e pagamentos apontam para este número.</summary>
    public int Numero { get; private set; }
    public DateTime RecebidoEm { get; private set; }
    public string RecebidoPor { get; private set; } = "";
    public decimal Subtotal { get; private set; }
    public decimal TaxaServico { get; private set; }
    public decimal Desconto { get; private set; }
    public decimal Troco { get; private set; }
    public decimal Total => Subtotal + TaxaServico - Desconto;

    private RecebimentoParcial() { }

    internal RecebimentoParcial(int numero, decimal subtotal, decimal taxaServico, decimal desconto, decimal troco, string por, DateTime agora)
    {
        Numero = numero;
        Subtotal = subtotal;
        TaxaServico = taxaServico;
        Desconto = desconto;
        Troco = troco;
        RecebidoPor = por;
        RecebidoEm = agora;
    }
}
