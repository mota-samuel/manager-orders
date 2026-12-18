namespace TiuDri.Communication.Responses;

/// <summary>
/// Tempo de cozinha: minutos por lanche (média dos pedidos prontos nas últimas 2 h, ou do dia), o piso de um pedido pequeno,
/// a fila atual e a previsão de um pedido novo de 1 lanche. Previsão de N lanches = máx(piso, (fila + N) × minutos por lanche).
/// </summary>
public record ResponseCozinhaJson(double? MinutosPorLanche, int? PisoMinutos, int PedidosConsiderados, bool SoDoDia,
    int LanchesNaFila, int? PrevisaoUmLanche, IEnumerable<ResponsePedidoNaFilaJson> Fila);

public record ResponsePedidoNaFilaJson(int ComandaId, string Identificacao, bool ContaFechada, DateTime EnviadoEm, int Lanches);
