namespace TiuDri.Web.Domain;

public record PagamentoInformado(FormaPagamento Forma, decimal Valor);

public record ResultadoFechamento(
    bool Ok,
    string? Erro,
    IReadOnlyList<Pagamento> Pagamentos,
    decimal Troco,
    decimal Falta);

/// <summary>
/// Regras de pagamento misto:
/// - Pix e cartão não geram troco, então somados não podem passar do total.
/// - O dinheiro cobre o restante; o que passar vira troco.
/// </summary>
public static class Fechamento
{
    public static ResultadoFechamento Calcular(decimal total, IEnumerable<PagamentoInformado> informados)
    {
        var lista = informados.ToList();
        var vazio = Array.Empty<Pagamento>();

        if (total < 0)
            return new(false, "O desconto não pode ser maior que a conta.", vazio, 0, 0);
        if (lista.Any(p => p.Valor <= 0))
            return new(false, "Todos os pagamentos devem ter valor maior que zero.", vazio, 0, 0);

        var semTroco = lista.Where(p => p.Forma != FormaPagamento.Dinheiro).Sum(p => p.Valor);
        if (semTroco > total)
            return new(false, $"Pix/cartão somam {Moeda.F(semTroco)}, mais que o total de {Moeda.F(total)}. Só dinheiro pode gerar troco.", vazio, 0, 0);

        var informado = lista.Sum(p => p.Valor);
        if (informado < total)
        {
            var falta = total - informado;
            return new(false, $"Falta receber {Moeda.F(falta)}.", vazio, 0, falta);
        }

        var troco = informado - total;

        // Abate o troco dos pagamentos em dinheiro, do último para o primeiro.
        var pagamentos = lista.Select(p => new Pagamento { Forma = p.Forma, Valor = p.Valor, ValorRecebido = p.Valor }).ToList();
        var aAbater = troco;
        for (var i = pagamentos.Count - 1; i >= 0 && aAbater > 0; i--)
        {
            if (pagamentos[i].Forma != FormaPagamento.Dinheiro) continue;
            var abate = Math.Min(aAbater, pagamentos[i].Valor);
            pagamentos[i].Valor -= abate;
            aAbater -= abate;
        }
        pagamentos.RemoveAll(p => p.Valor == 0 && p.ValorRecebido == 0);

        return new(true, null, pagamentos, troco, 0);
    }
}
