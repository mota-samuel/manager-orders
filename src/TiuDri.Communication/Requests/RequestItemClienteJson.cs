using TiuDri.Communication.Enums;

namespace TiuDri.Communication.Requests;

/// <param name="Consumo">O cliente na mesa pode pedir um item para levar; nulo = comer aqui (segue a comanda).</param>
public record RequestItemClienteJson(int ProdutoId, int Quantidade, string? Observacao,
    List<int>? SemIngredienteIds, List<int>? AdicionalIds, bool? EntregarAgora, FormaConsumo? Consumo = null);
