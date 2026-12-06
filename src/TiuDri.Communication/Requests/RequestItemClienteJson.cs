namespace TiuDri.Communication.Requests;

public record RequestItemClienteJson(int ProdutoId, int Quantidade, string? Observacao,
    List<int>? SemIngredienteIds, List<int>? AdicionalIds, bool? EntregarAgora);
