namespace TiuDri.Communication.Requests;

/// <summary>
/// Pagamento com Pix no fechamento: o cupom sai com a conta e o QR juntos.
/// <paramref name="ItemIds"/> nulo = a conta inteira (o que está em aberto); preenchido = só esses itens (por itens).
/// <paramref name="TaxaServico"/> e <paramref name="Desconto"/> em reais, como na tela de fechamento.
/// </summary>
public record RequestCobrancaPixJson(decimal Valor, List<int>? ItemIds = null, decimal TaxaServico = 0, decimal Desconto = 0,
    Dictionary<int, int>? Quantidades = null);
