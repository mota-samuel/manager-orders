namespace TiuDri.Communication.Responses;

public record ResponseHistoricoJson(DateOnly Data, decimal TotalVendido, int QtdFechadas, int QtdCanceladas,
    IEnumerable<ResponseTotalPorFormaJson> PorForma, IEnumerable<ResponseComandaResumoJson> Comandas);
