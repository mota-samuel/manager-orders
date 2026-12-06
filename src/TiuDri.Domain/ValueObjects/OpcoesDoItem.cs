namespace TiuDri.Domain.ValueObjects;

/// <summary>
/// Escolhas do cliente para um item. Listas nulas significam "manter como está"
/// (usado ao editar só quantidade/observação). <paramref name="AjusteTroca"/> nulo também mantém o atual.
/// </summary>
public record OpcoesDoItem(
    int Quantidade, string? Observacao, IReadOnlyCollection<int>? SemIngredienteIds, IReadOnlyCollection<int>? AdicionalIds,
    decimal? AjusteTroca = null);
