using TiuDri.Domain.Entities;
using TiuDri.Domain.Enums;

namespace TiuDri.Domain.Services.Cozinha;

/// <summary>Comanda com lanches na cozinha ainda não prontos (aparece na fila do painel).</summary>
public record PedidoNaFila(int ComandaId, string Identificacao, bool ContaFechada, DateTime EnviadoEm, int Lanches);

/// <summary>
/// Tempo de cozinha calculado com os pedidos já prontos:
/// cada pedido (um envio de uma comanda) leva X minutos para N lanches; o tempo por lanche é a soma dos minutos
/// dividida pela soma dos lanches. A previsão de um pedido novo é (lanches na fila + lanches dele) × tempo por lanche,
/// nunca menos que o <see cref="PisoMinutos"/> (o tempo típico de um pedido pequeno: a chapa não fica pronta em 2 min
/// só porque a fila está vazia).
/// </summary>
public record EstimativaCozinha(
    double? MinutosPorLanche, int? PisoMinutos, int PedidosConsiderados, bool SoDoDia,
    int LanchesNaFila, IReadOnlyList<PedidoNaFila> Fila)
{
    /// <summary>Minutos previstos para um pedido novo com <paramref name="lanches"/> lanches, entrando agora na fila.</summary>
    public int? PrevisaoMinutos(int lanches) => MinutosPorLanche is not double m
        ? null
        : Math.Max(PisoMinutos ?? 0, (int)Math.Ceiling((LanchesNaFila + Math.Max(lanches, 0)) * m));
}

public static class TempoDeCozinha
{
    /// <summary>Janela principal: o movimento do momento.</summary>
    public static readonly TimeSpan Janela = TimeSpan.FromHours(2);
    /// <summary>Com menos pedidos prontos que isso na janela, usa o dia todo.</summary>
    public const int MinimoDePedidos = 3;
    /// <summary>Pedido "pronto" antes disso foi toque por engano; depois disso, esqueceram de marcar: ficam fora da média.</summary>
    public static readonly TimeSpan MenorTempoValido = TimeSpan.FromMinutes(1);
    public static readonly TimeSpan MaiorTempoValido = TimeSpan.FromMinutes(120);
    /// <summary>Envio mais antigo que isso e não marcado como pronto sai da fila (esqueceram de marcar).</summary>
    public static readonly TimeSpan ValidadeNaFila = TimeSpan.FromHours(2);

    private record Pedido(DateTime EnviadoEm, DateTime ProntoEm, int Lanches)
    {
        public double Minutos => (ProntoEm - EnviadoEm).TotalMinutes;
    }

    /// <param name="comandas">Comandas (abertas ou fechadas) com envios do dia, com os itens.</param>
    public static EstimativaCozinha Calcular(IEnumerable<Comanda> comandas, DateTime agora)
    {
        var validas = comandas.Where(c => c.Status != StatusComanda.Cancelada).ToList();

        // Cada envio de uma comanda é um pedido (mesmo EnviadoEm); os itens dele ficam prontos juntos.
        var prontos = validas
            .SelectMany(c => c.Itens
                .Where(i => i.Status == StatusItem.Enviado && !i.Bebida && i.EnviadoEm != null && i.ProntoEm != null)
                .GroupBy(i => (i.EnviadoEm!.Value, i.ProntoEm!.Value))
                .Select(g => new Pedido(g.Key.Item1, g.Key.Item2, g.Sum(i => i.Quantidade))))
            .Where(p => p.ProntoEm >= Desde(agora) && p.ProntoEm <= agora && p.Lanches > 0)
            .Where(p => p.Minutos >= MenorTempoValido.TotalMinutes && p.Minutos <= MaiorTempoValido.TotalMinutes)
            .ToList();

        var recentes = prontos.Where(p => p.ProntoEm >= agora - Janela).ToList();
        var soDoDia = recentes.Count < MinimoDePedidos;
        var usados = soDoDia ? prontos : recentes;

        double? porLanche = usados.Count == 0 ? null : usados.Sum(p => p.Minutos) / usados.Sum(p => p.Lanches);
        var pequenos = usados.Where(p => p.Lanches == 1).ToList();
        int? piso = usados.Count == 0 ? null : (int)Math.Round(Mediana((pequenos.Count > 0 ? pequenos : usados).Select(p => p.Minutos)));

        var fila = validas
            .Select(c => (c, itens: c.ItensNaCozinha.Where(i => i.EnviadoEm >= agora - ValidadeNaFila).ToList()))
            .Where(x => x.itens.Count > 0)
            // Uma linha por comanda ("Pronto" marca tudo o que ela tem na cozinha), desde o envio mais antigo.
            .Select(x => new PedidoNaFila(x.c.Id, x.c.Identificacao, x.c.Status == StatusComanda.Fechada,
                x.itens.Min(i => i.EnviadoEm!.Value), x.itens.Sum(i => i.Quantidade)))
            .OrderBy(p => p.EnviadoEm)
            .ToList();

        return new EstimativaCozinha(porLanche is double m ? Math.Round(m, 1) : null, piso, usados.Count, soDoDia,
            fila.Sum(p => p.Lanches), fila);
    }

    /// <summary>Começo do dia, ou 2 h atrás se for mais cedo (depois da meia-noite o movimento das 23 h ainda vale).</summary>
    public static DateTime Desde(DateTime agora) => agora - Janela < agora.Date ? agora - Janela : agora.Date;

    private static double Mediana(IEnumerable<double> valores)
    {
        var v = valores.OrderBy(x => x).ToList();
        return v.Count % 2 == 1 ? v[v.Count / 2] : (v[v.Count / 2 - 1] + v[v.Count / 2]) / 2;
    }
}
