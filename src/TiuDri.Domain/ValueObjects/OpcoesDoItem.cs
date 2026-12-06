namespace TiuDri.Domain.ValueObjects;

/// <summary>
/// Escolhas do cliente para um item. Listas nulas significam "manter como está"
/// (usado ao editar só quantidade/observação). <paramref name="AjusteTroca"/> e <paramref name="EntregarAgora"/>
/// nulos também mantêm o atual.
/// </summary>
public record OpcoesDoItem(
    int Quantidade, string? Observacao, IReadOnlyCollection<int>? SemIngredienteIds, IReadOnlyCollection<int>? AdicionalIds,
    decimal? AjusteTroca = null, bool? EntregarAgora = null);
