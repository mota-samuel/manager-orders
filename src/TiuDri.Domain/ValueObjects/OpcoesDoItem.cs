using TiuDri.Domain.Enums;

namespace TiuDri.Domain.ValueObjects;

/// <summary>
/// Escolhas do cliente para um item. Listas nulas significam "manter como está"
/// (usado ao editar só quantidade/observação). <paramref name="AjusteTroca"/> e <paramref name="EntregarAgora"/>
/// nulos também mantêm o atual. <paramref name="Consumo"/> nulo mantém o atual (no item novo, segue a comanda);
/// igual ao da comanda = volta a seguir a comanda. <paramref name="Valor"/>: preço de uma unidade, só para produto de
/// preço livre ("Diversos"); obrigatório ao lançar, nulo na edição mantém.
/// </summary>
public record OpcoesDoItem(
    int Quantidade, string? Observacao, IReadOnlyCollection<int>? SemIngredienteIds, IReadOnlyCollection<int>? AdicionalIds,
    decimal? AjusteTroca = null, bool? EntregarAgora = null, FormaConsumo? Consumo = null, decimal? Valor = null);
