using TiuDri.Communication.Enums;

namespace TiuDri.Communication.Responses;

public record ResponseComandaJson(int Id, TipoComanda Tipo, int? Mesa, string? Cliente, StatusComanda Status, string Identificacao,
    DateTime AbertaEm, string AbertaPor, DateTime? FechadaEm, string? FechadaPor, DateTime? CanceladaEm, string? CanceladaPor,
    string? MotivoCancelamento, decimal Subtotal, decimal TaxaServico, decimal Desconto, decimal Total, decimal Troco,
    IEnumerable<ResponseItemComandaJson> Itens, IEnumerable<ResponsePagamentoJson> Pagamentos,
    decimal SubtotalEmAberto, decimal JaRecebido, decimal Restante, IEnumerable<ResponseRecebimentoParcialJson> Parciais,
    FormaConsumo Consumo = FormaConsumo.Aqui);
