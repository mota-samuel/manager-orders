using TiuDri.Communication.Enums;

namespace TiuDri.Communication.Responses;

public record ResponsePagamentoJson(FormaPagamento Forma, decimal Valor, decimal ValorRecebido, int? Parcial);
