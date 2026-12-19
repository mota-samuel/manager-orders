namespace TiuDri.Domain.Services.Cozinha;

/// <summary>Um item de lanche enviado para a cozinha (bebida não entra), só o que o modelo precisa.</summary>
public record ItemEnviado(int ComandaId, DateTime EnviadoEm, DateTime? ProntoEm, int Quantidade);

/// <summary>Um envio (pedido) já pronto, com quantos lanches já estavam na cozinha quando ele entrou.</summary>
public record PedidoHistorico(DateTime EnviadoEm, DateTime ProntoEm, int Lanches, int FilaNoEnvio)
{
    public double Minutos => (ProntoEm - EnviadoEm).TotalMinutes;
}

/// <summary>
/// Previsão por regressão linear com os pedidos já prontos:
/// <c>tempo = TempoFixo + PorLanche × lanches do pedido + PorLancheNaFila × lanches já na cozinha</c>.
/// Pedidos recentes pesam mais (meia-vida de <see cref="MeiaVidaDias"/> dias). <see cref="Margem80"/> é quanto
/// somar para cobrir 80% dos pedidos ("até X min em 8 de cada 10").
/// </summary>
public record ModeloDeTempo(double TempoFixo, double PorLanche, double PorLancheNaFila, double Margem80, int Pedidos)
{
    /// <summary>Menos pedidos prontos que isso: o modelo não é confiável e vale a média simples (<see cref="TempoDeCozinha"/>).</summary>
    public const int MinimoDePedidos = 20;
    public const double MeiaVidaDias = 14;
    public static readonly TimeSpan Historico = TimeSpan.FromDays(60);

    public int Prever(int lanches, int fila) =>
        Math.Max(1, (int)Math.Round(TempoFixo + PorLanche * Math.Max(lanches, 0) + PorLancheNaFila * Math.Max(fila, 0)));

    /// <summary>Limite que cobre 80% dos pedidos.</summary>
    public int Ate(int lanches, int fila) => Prever(lanches, fila) + (int)Math.Ceiling(Margem80);

    /// <summary>Junta os itens em envios (mesma comanda e mesmo horário de envio) e calcula a fila de cada um no momento do envio.</summary>
    public static List<PedidoHistorico> MontarHistorico(IEnumerable<ItemEnviado> itens)
    {
        var envios = Envios(itens);
        var lista = new List<PedidoHistorico>();
        for (var k = 0; k < envios.Count; k++)
        {
            var e = envios[k];
            if (e.ProntoEm is not DateTime pronto) continue;
            var minutos = (pronto - e.EnviadoEm).TotalMinutes;
            if (minutos < TempoDeCozinha.MenorTempoValido.TotalMinutes || minutos > TempoDeCozinha.MaiorTempoValido.TotalMinutes) continue;
            lista.Add(new PedidoHistorico(e.EnviadoEm, pronto, e.Lanches, FilaNoEnvio(envios, k)));
        }
        return lista;
    }

    /// <summary>Lanches que já estavam na cozinha quando o envio <paramref name="k"/> entrou (envios ordenados por horário).</summary>
    public static int FilaNoEnvio(IReadOnlyList<Envio> envios, int k)
    {
        var e = envios[k];
        var fila = 0;
        for (var j = k - 1; j >= 0 && envios[j].EnviadoEm >= e.EnviadoEm - TempoDeCozinha.ValidadeNaFila; j--)
        {
            var antes = envios[j];
            if (antes.EnviadoEm < e.EnviadoEm && (antes.ProntoEm is null || antes.ProntoEm > e.EnviadoEm)) fila += antes.Lanches;
        }
        return fila;
    }

    public record Envio(int ComandaId, DateTime EnviadoEm, DateTime? ProntoEm, int Lanches);

    public static List<Envio> Envios(IEnumerable<ItemEnviado> itens) => itens
        .Where(i => i.Quantidade > 0)
        .GroupBy(i => (i.ComandaId, i.EnviadoEm))
        // Envio pronto só quando todos os itens dele foram marcados.
        .Select(g => new Envio(g.Key.ComandaId, g.Key.EnviadoEm,
            g.All(i => i.ProntoEm != null) ? g.Max(i => i.ProntoEm) : null, g.Sum(i => i.Quantidade)))
        .OrderBy(e => e.EnviadoEm).ToList();

    /// <summary>Ajusta o modelo; nulo se houver poucos pedidos.</summary>
    public static ModeloDeTempo? Ajustar(IReadOnlyList<PedidoHistorico> pedidos, DateTime agora)
    {
        if (pedidos.Count < MinimoDePedidos) return null;
        var pesos = pedidos.Select(p => Math.Pow(0.5, Math.Max(0, (agora - p.ProntoEm).TotalDays) / MeiaVidaDias)).ToArray();
        var y = pedidos.Select(p => p.Minutos).ToArray();
        double[] Coluna(Func<PedidoHistorico, double> f) => pedidos.Select(f).ToArray();
        var colunas = new List<double[]> { Coluna(_ => 1), Coluna(p => p.Lanches), Coluna(p => p.FilaNoEnvio) };

        // Tira a variável que sair negativa (mais lanches não deixa mais rápido) ou que não variou, e ajusta de novo.
        var usadas = new List<int> { 0, 1, 2 };
        double[] b;
        while (true)
        {
            b = MinimosQuadrados(usadas.Select(c => colunas[c]).ToList(), y, pesos) ?? [];
            var negativa = b.Length == 0 ? usadas.Skip(1).LastOrDefault(-1)
                : usadas.Select((c, k) => (c, k)).Where(x => x.c > 0 && b[x.k] < 0).Select(x => x.c).DefaultIfEmpty(-1).First();
            if (negativa < 1) break;
            usadas.Remove(negativa);
        }
        if (b.Length == 0) return null;
        double Coef(int c) => usadas.IndexOf(c) is var k and >= 0 ? b[k] : 0;
        var modelo = new ModeloDeTempo(Coef(0), Coef(1), Coef(2), 0, pedidos.Count);

        var residuos = pedidos.Select((p, k) => (r: p.Minutos - (modelo.TempoFixo + modelo.PorLanche * p.Lanches + modelo.PorLancheNaFila * p.FilaNoEnvio), w: pesos[k]));
        return modelo with
        {
            TempoFixo = Math.Round(modelo.TempoFixo, 2), PorLanche = Math.Round(modelo.PorLanche, 2),
            PorLancheNaFila = Math.Round(modelo.PorLancheNaFila, 2),
            Margem80 = Math.Round(Math.Max(0, Percentil(residuos, 0.8)), 1),
        };
    }

    /// <summary>Mínimos quadrados ponderados pelas equações normais; nulo se o sistema não tiver solução única.</summary>
    internal static double[]? MinimosQuadrados(IReadOnlyList<double[]> x, double[] y, double[] w)
    {
        var n = x.Count;
        var a = new double[n, n + 1];
        for (var i = 0; i < n; i++)
        {
            for (var j = 0; j < n; j++)
                for (var k = 0; k < y.Length; k++) a[i, j] += w[k] * x[i][k] * x[j][k];
            for (var k = 0; k < y.Length; k++) a[i, n] += w[k] * x[i][k] * y[k];
        }
        // Eliminação de Gauss com pivô parcial.
        for (var c = 0; c < n; c++)
        {
            var piv = Enumerable.Range(c, n - c).MaxBy(r => Math.Abs(a[r, c]));
            if (Math.Abs(a[piv, c]) < 1e-9) return null;
            for (var j = 0; j <= n; j++) (a[c, j], a[piv, j]) = (a[piv, j], a[c, j]);
            for (var r = 0; r < n; r++)
            {
                if (r == c) continue;
                var f = a[r, c] / a[c, c];
                for (var j = c; j <= n; j++) a[r, j] -= f * a[c, j];
            }
        }
        return Enumerable.Range(0, n).Select(i => a[i, n] / a[i, i]).ToArray();
    }

    private static double Percentil(IEnumerable<(double Valor, double Peso)> dados, double p)
    {
        var ordenados = dados.OrderBy(d => d.Valor).ToList();
        var total = ordenados.Sum(d => d.Peso);
        var acumulado = 0.0;
        foreach (var d in ordenados)
        {
            acumulado += d.Peso;
            if (acumulado >= p * total) return d.Valor;
        }
        return ordenados.Count > 0 ? ordenados[^1].Valor : 0;
    }
}
