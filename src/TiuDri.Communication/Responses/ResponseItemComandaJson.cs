using TiuDri.Communication.Enums;

namespace TiuDri.Communication.Responses;

public record ResponseItemComandaJson(int Id, int ProdutoId, string NomeProduto, decimal PrecoUnitario, int Quantidade, string? Observacao,
    IEnumerable<string> SemIngredientes, IEnumerable<ResponseAdicionalDoItemJson> Adicionais, decimal AjusteTroca, bool Bebida, bool EntregarAgora, StatusItem Status,
    DateTime LancadoEm, string LancadoPor, DateTime? EnviadoEm, DateTime? CanceladoEm, string? CanceladoPor, decimal Total, int? Parcial, bool PeloCliente,
    IEnumerable<ResponseIngredienteRetiradoJson> Retirados, decimal DescontoRetirada,
    // A forma valendo para o item (a dele ou a da comanda).
    FormaConsumo Consumo = FormaConsumo.Aqui,
    DateTime? ProntoEm = null);

/// <summary>Ingrediente tirado: <paramref name="Quantidade"/> de <paramref name="DeTotal"/>, com o desconto por unidade da época.</summary>
public record ResponseIngredienteRetiradoJson(string Nome, int Quantidade, int DeTotal, decimal Desconto);
