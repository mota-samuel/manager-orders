using TiuDri.Communication.Enums;

namespace TiuDri.Communication.Requests;

public record RequestPagamentoJson(FormaPagamento Forma, decimal Valor);
