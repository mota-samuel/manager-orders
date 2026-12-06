using TiuDri.Communication.Enums;

namespace TiuDri.Communication.Responses;

public record ResponseItemComandaJson(int Id, int ProdutoId, string NomeProduto, decimal PrecoUnitario, int Quantidade, string? Observacao,
    IEnumerable<string> SemIngredientes, IEnumerable<ResponseAdicionalDoItemJson> Adicionais, decimal AjusteTroca, bool Bebida, bool EntregarAgora, StatusItem Status,
    DateTime LancadoEm, string LancadoPor, DateTime? EnviadoEm, DateTime? CanceladoEm, string? CanceladoPor, decimal Total, int? Parcial, bool PeloCliente);
