using TiuDri.Communication.Enums;

namespace TiuDri.Communication.Responses;

public record ResponseComandaResumoJson(int Id, TipoComanda Tipo, int? Mesa, string? Cliente, StatusComanda Status, string Identificacao,
    DateTime AbertaEm, string AbertaPor, DateTime? FechadaEm, DateTime? CanceladaEm, decimal Total, int QtdItens, int QtdPendentes, int QtdDoCliente, DateTime? UltimoEnvioEm,
    IEnumerable<ResponsePagamentoResumoJson> Pagamentos, FormaConsumo Consumo = FormaConsumo.Aqui);
