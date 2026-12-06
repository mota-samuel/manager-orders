using TiuDri.Domain.Comum;
using TiuDri.Domain.Entities;
using TiuDri.Domain.Enums;
using TiuDri.Domain.ValueObjects;
using TiuDri.Exception;

namespace TiuDri.Domain.Services.Fechamento;

public record ResultadoFechamento(bool Ok, string? Erro, IReadOnlyList<Pagamento> Pagamentos, decimal Troco, decimal Falta);

/// <summary>
/// Serviço de domínio do pagamento misto:
/// - Pix e cartão não geram troco, então somados não podem passar do total;
/// - o dinheiro cobre o restante, e o que passar vira troco.
/// </summary>
public static class CalculadoraFechamento
{
    public static ResultadoFechamento Calcular(decimal total, IEnumerable<PagamentoInformado> informados)
    {
        var lista = informados.ToList();
        var vazio = Array.Empty<Pagamento>();

        if (total < 0)
            return new(false, MensagensDeErro.DESCONTO_MAIOR_QUE_CONTA, vazio, 0, 0);
        if (lista.Any(p => p.Valor <= 0))
            return new(false, MensagensDeErro.PAGAMENTO_ZERADO, vazio, 0, 0);
        if (lista.Any(p => !Enum.IsDefined(p.Forma)))
            return new(false, MensagensDeErro.FORMA_PAGAMENTO_INVALIDA, vazio, 0, 0);

        var semTroco = lista.Where(p => p.Forma != FormaPagamento.Dinheiro).Sum(p => p.Valor);
        if (semTroco > total)
            return new(false, string.Format(MensagensDeErro.SEM_TROCO_EXCEDE_TOTAL, Moeda.F(semTroco), Moeda.F(total)), vazio, 0, 0);

        var informado = lista.Sum(p => p.Valor);
        if (informado < total)
        {
            var falta = total - informado;
            return new(false, string.Format(MensagensDeErro.FALTA_RECEBER, Moeda.F(falta)), vazio, 0, falta);
        }

        var troco = informado - total;

        // Abate o troco dos pagamentos em dinheiro, do último para o primeiro.
        var valores = lista.Select(p => p.Valor).ToArray();
        var aAbater = troco;
        for (var i = lista.Count - 1; i >= 0 && aAbater > 0; i--)
        {
            if (lista[i].Forma != FormaPagamento.Dinheiro) continue;
            var abate = Math.Min(aAbater, valores[i]);
            valores[i] -= abate;
            aAbater -= abate;
        }

        var pagamentos = lista.Select((p, i) => new Pagamento(p.Forma, valores[i], p.Valor)).ToList();
        return new(true, null, pagamentos, troco, 0);
    }
}
