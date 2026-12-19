namespace TiuDri.Communication.Responses;

/// <summary>
/// Tempo de cozinha: minutos por lanche (média dos pedidos prontos nas últimas 2 h, ou do dia), o piso de um pedido pequeno,
/// a fila atual e a previsão de um pedido novo de 1 lanche. Previsão de N lanches = máx(piso, (fila + N) × minutos por lanche).
/// </summary>
public record ResponseCozinhaJson(double? MinutosPorLanche, int? PisoMinutos, int PedidosConsiderados, bool SoDoDia,
    int LanchesNaFila, int? PrevisaoUmLanche, IEnumerable<ResponsePedidoNaFilaJson> Fila,
    // Com pedidos suficientes (20+ prontos nos últimos 60 dias), a previsão vem deste modelo; nulo = média simples acima.
    ResponseModeloTempoJson? Modelo = null, int? PrevisaoUmLancheAte = null);

/// <summary>
/// Previsão = TempoFixo + PorLanche × lanches do pedido + PorLancheNaFila × lanches na fila (mínimo 1 min);
/// somando <paramref name="Margem80"/> cobre 8 de cada 10 pedidos. <paramref name="Pedidos"/>: quantos pedidos prontos entraram no cálculo.
/// </summary>
public record ResponseModeloTempoJson(double TempoFixo, double PorLanche, double PorLancheNaFila, double Margem80, int Pedidos);

/// <param name="PrevistoEm">Quando deve ficar pronto, pelo modelo (nulo sem modelo).</param>
public record ResponsePedidoNaFilaJson(int ComandaId, string Identificacao, bool ContaFechada, DateTime EnviadoEm, int Lanches,
    DateTime? PrevistoEm = null);
