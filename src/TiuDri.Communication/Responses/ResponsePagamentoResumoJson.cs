using TiuDri.Communication.Enums;

namespace TiuDri.Communication.Responses;

public record ResponsePagamentoResumoJson(FormaPagamento Forma, decimal Valor);
