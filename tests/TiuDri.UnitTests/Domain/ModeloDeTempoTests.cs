using TiuDri.Domain.Services.Cozinha;

namespace TiuDri.UnitTests.Domain;

/// <summary>Regressão do tempo de cozinha: tempo fixo + por lanche do pedido + por lanche na fila, com margem de 80%.</summary>
public class ModeloDeTempoTests
{
    private static readonly DateTime Agora = new(2026, 12, 19, 22, 0, 0);

    /// <summary>Pedidos que seguem exatamente tempo = 6 + 2 × lanches + 1 × fila (com um ruído pequeno e fixo).</summary>
    private static List<PedidoHistorico> Sinteticos(int quantos, Func<int, int, double> tempo, double diasAtras = 1)
    {
        var lista = new List<PedidoHistorico>();
        for (var k = 0; k < quantos; k++)
        {
            int lanches = 1 + k % 4, fila = (k * 3) % 7;
            var ruido = (k % 3 - 1) * 0.5;   // -0,5 / 0 / +0,5
            var envio = Agora.AddDays(-diasAtras).AddMinutes(-k * 10);
            lista.Add(new PedidoHistorico(envio, envio.AddMinutes(tempo(lanches, fila) + ruido), lanches, fila));
        }
        return lista;
    }

    [Fact]
    public void Recupera_tempo_fixo_por_lanche_e_por_lanche_na_fila()
    {
        var m = ModeloDeTempo.Ajustar(Sinteticos(40, (n, f) => 6 + 2 * n + f), Agora)!;
        Assert.InRange(m.TempoFixo, 5.5, 6.5);
        Assert.InRange(m.PorLanche, 1.8, 2.2);
        Assert.InRange(m.PorLancheNaFila, 0.8, 1.2);
        Assert.Equal(40, m.Pedidos);
        Assert.Equal(6 + 2 * 2 + 5, m.Prever(2, 5));
        Assert.InRange(m.Margem80, 0, 1);   // ruído de no máximo meio minuto
        Assert.True(m.Ate(2, 5) >= m.Prever(2, 5));
    }

    [Fact]
    public void Com_poucos_pedidos_nao_ha_modelo()
    {
        Assert.Null(ModeloDeTempo.Ajustar(Sinteticos(ModeloDeTempo.MinimoDePedidos - 1, (n, f) => 10), Agora));
    }

    [Fact]
    public void Variavel_que_nao_varia_ou_daria_negativo_fica_de_fora()
    {
        // Fila sempre vazia: só tempo fixo e por lanche.
        var semFila = Sinteticos(30, (n, _) => 8 + 3 * n).Select(p => p with { FilaNoEnvio = 0 }).ToList();
        var m = ModeloDeTempo.Ajustar(semFila, Agora)!;
        Assert.Equal(0, m.PorLancheNaFila);
        Assert.InRange(m.PorLanche, 2.7, 3.3);

        // Pedido maior "mais rápido" (dado estranho): não dá coeficiente negativo.
        var estranho = ModeloDeTempo.Ajustar(Sinteticos(30, (n, f) => 20 - 2 * n + f), Agora)!;
        Assert.True(estranho.PorLanche >= 0);
    }

    [Fact]
    public void Pedidos_recentes_pesam_mais_que_os_antigos()
    {
        // Há 50 dias a cozinha era lenta (20 + 4/lanche); nesta semana está rápida (5 + 1/lanche).
        var antigos = Sinteticos(40, (n, _) => 20 + 4 * n, diasAtras: 50);
        var recentes = Sinteticos(40, (n, _) => 5 + 1 * n, diasAtras: 2);
        var m = ModeloDeTempo.Ajustar([.. antigos, .. recentes], Agora)!;
        Assert.InRange(m.Prever(2, 0), 6, 10);   // perto dos 7 min de agora, longe dos 28 de antes
    }

    [Fact]
    public void Historico_junta_envios_e_calcula_a_fila_no_momento_do_envio()
    {
        var t = Agora.AddHours(-1);
        ItemEnviado[] itens = [
            new(1, t, t.AddMinutes(15), 2),                       // A: 2 lanches, pronto em 15 min
            new(1, t, t.AddMinutes(15), 1),                       //    (mesmo envio: 3 lanches)
            new(2, t.AddMinutes(5), t.AddMinutes(20), 2),         // B: entrou com A na cozinha (3)
            new(3, t.AddMinutes(16), t.AddMinutes(30), 1),        // C: A já saiu, B ainda lá (2)
            new(4, t.AddMinutes(18), null, 4),                    // D: ainda na cozinha, não entra no histórico
            new(5, t.AddMinutes(19), t.AddMinutes(19.2), 1),      // E: "pronto" em 12 s = engano, fica fora
        ];
        var h = ModeloDeTempo.MontarHistorico(itens);

        Assert.Equal(3, h.Count);
        Assert.Equal((3, 0), (h[0].Lanches, h[0].FilaNoEnvio));
        Assert.Equal((2, 3), (h[1].Lanches, h[1].FilaNoEnvio));
        Assert.Equal((1, 2), (h[2].Lanches, h[2].FilaNoEnvio));
    }
}
