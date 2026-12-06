using TiuDri.Domain.Enums;

namespace TiuDri.Domain.Entities;

public class Pagamento : Entidade
{
    public int ComandaId { get; private set; }
    public FormaPagamento Forma { get; private set; }
    /// <summary>Valor abatido da conta.</summary>
    public decimal Valor { get; private set; }
    /// <summary>Valor entregue pelo cliente (só difere de Valor no dinheiro com troco).</summary>
    public decimal ValorRecebido { get; private set; }
    /// <summary>Número do recebimento parcial que pagou isto; nulo = pago no fechamento.</summary>
    public int? Parcial { get; private set; }

    private Pagamento() { }

    public Pagamento(FormaPagamento forma, decimal valor, decimal valorRecebido)
    {
        Forma = forma;
        Valor = valor;
        ValorRecebido = valorRecebido;
    }

    internal void MarcarParcial(int numero) => Parcial = numero;
}
