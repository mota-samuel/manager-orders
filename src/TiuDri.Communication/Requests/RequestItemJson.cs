namespace TiuDri.Communication.Requests;

/// <summary>Listas nulas = manter como estão (edição só de quantidade/observação).</summary>
public record RequestItemJson(int ProdutoId, int Quantidade, string? Observacao, List<int>? SemIngredienteIds, List<int>? AdicionalIds);
