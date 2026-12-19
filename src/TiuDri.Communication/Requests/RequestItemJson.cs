using TiuDri.Communication.Enums;

namespace TiuDri.Communication.Requests;

/// <summary>
/// Listas nulas = manter como estão (edição só de quantidade/observação).
/// <paramref name="SemIngredienteIds"/>: o mesmo id repetido tira mais de uma unidade (ex.: 2× hambúrguer = tira os 2 do Duplo).
/// <paramref name="AdicionalIds"/>: idem, o id repetido põe mais de uma unidade (ex.: 2× ovo).
/// <paramref name="AjusteTroca"/>: ajuste por unidade (zero ou negativo) decidido pelo atendente quando
/// o cliente tira ingrediente e põe adicional; nulo = manter o atual.
/// <paramref name="EntregarAgora"/>: só para bebidas; true = sai num cupom próprio, sem esperar o lanche.
/// <paramref name="Consumo"/>: comer aqui/levar/retirada só deste item; igual ao da comanda = segue a comanda; nulo = mantém.
/// </summary>
public record RequestItemJson(int ProdutoId, int Quantidade, string? Observacao, List<int>? SemIngredienteIds, List<int>? AdicionalIds,
    decimal? AjusteTroca = null, bool? EntregarAgora = null, FormaConsumo? Consumo = null,
    // Preço de uma unidade, só para produto de preço livre ("Diversos").
    decimal? Valor = null);
