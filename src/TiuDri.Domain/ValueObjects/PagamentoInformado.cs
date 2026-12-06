using TiuDri.Domain.Enums;

namespace TiuDri.Domain.ValueObjects;

/// <summary>Valor entregue pelo cliente numa forma de pagamento.</summary>
public record PagamentoInformado(FormaPagamento Forma, decimal Valor);
