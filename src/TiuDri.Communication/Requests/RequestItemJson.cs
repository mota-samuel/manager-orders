namespace TiuDri.Communication.Requests;

/// <summary>
/// Listas nulas = manter como estão (edição só de quantidade/observação).
/// <paramref name="AjusteTroca"/>: ajuste por unidade (zero ou negativo) decidido pelo atendente quando
/// o cliente tira ingrediente e põe adicional; nulo = manter o atual.
/// <paramref name="EntregarAgora"/>: só para bebidas; true = sai num cupom próprio, sem esperar o lanche.
/// </summary>
public record RequestItemJson(int ProdutoId, int Quantidade, string? Observacao, List<int>? SemIngredienteIds, List<int>? AdicionalIds,
    decimal? AjusteTroca = null, bool? EntregarAgora = null);
