using TiuDri.Domain.Entities;
using TiuDri.Domain.Enums;
using TiuDri.Domain.Services.Cozinha;
using TiuDri.Domain.ValueObjects;
using TiuDri.Exception.ExceptionBase;
using TiuDri.UnitTests.Utilitarios;

namespace TiuDri.UnitTests.Domain;

/// <summary>Marcar pedido pronto e o tempo médio por lanche / previsão da fila.</summary>
public class TempoDeCozinhaTests
{
    private static readonly DateTime Hoje = new(2026, 12, 18, 19, 0, 0);
    private static readonly PagamentoInformado[] Cem = [new(FormaPagamento.Dinheiro, 500)];
    private static Produto Bebida() => Criar.Refrigerante().ComCategoria(new Categoria("Bebidas", 9, true, bebida: true).ComId(2));

    /// <summary>Comanda com <paramref name="lanches"/> X-Salada enviados em <paramref name="enviado"/> e, se informado, prontos em <paramref name="pronto"/>.</summary>
    private static Comanda Pedido(int lanches, DateTime enviado, DateTime? pronto = null, int bebidas = 0)
    {
        var c = Comanda.Abrir(TipoComanda.Balcao, null, null, "Ana", enviado);
        c.AdicionarItem(Criar.XSalada(), new OpcoesDoItem(lanches, null, [], [], 0, false), "Ana", enviado);
        if (bebidas > 0) c.AdicionarItem(Bebida(), new OpcoesDoItem(bebidas, null, [], [], 0, false), "Ana", enviado);
        c.Salvar();
        c.EnviarPendentes(enviado);
        if (pronto is DateTime p) c.MarcarPronto(p);
        return c;
    }

    [Fact]
    public void Pronto_marca_so_os_lanches_que_estavam_na_cozinha()
    {
        var c = Pedido(2, Hoje.AddMinutes(-10), bebidas: 1);
        Assert.Equal(1, c.MarcarPronto(Hoje));
        Assert.Empty(c.ItensNaCozinha);
        Assert.Null(c.Itens.Single(i => i.Bebida).ProntoEm);
        Assert.Throws<RegraDeNegocioException>(() => c.MarcarPronto(Hoje));
    }

    [Fact]
    public void Balcao_que_pagou_antes_pode_ser_marcado_pronto_depois_de_fechado()
    {
        var c = Comanda.Abrir(TipoComanda.Balcao, null, "João", "Ana", Hoje, FormaConsumo.Levar);
        c.AdicionarItem(Criar.XSalada(), new OpcoesDoItem(1, null, [], [], 0, false), "Ana", Hoje);
        c.Salvar();
        c.Fechar(0, 0, Cem, "Ana", Hoje, enviarPendentes: true);

        var e = TempoDeCozinha.Calcular([c], Hoje.AddMinutes(5));
        Assert.True(Assert.Single(e.Fila).ContaFechada);

        c.MarcarPronto(Hoje.AddMinutes(12));
        Assert.Empty(TempoDeCozinha.Calcular([c], Hoje.AddMinutes(13)).Fila);
    }

    [Fact]
    public void Tempo_por_lanche_e_o_tempo_dos_pedidos_dividido_pelos_lanches()
    {
        // 10 min para 1 lanche, 20 min para 4, 15 min para 5 → 45 min / 10 lanches = 4,5 min por lanche.
        Comanda[] prontos = [
            Pedido(1, Hoje.AddMinutes(-60), Hoje.AddMinutes(-50)),
            Pedido(4, Hoje.AddMinutes(-50), Hoje.AddMinutes(-30)),
            Pedido(5, Hoje.AddMinutes(-30), Hoje.AddMinutes(-15)),
        ];
        var e = TempoDeCozinha.Calcular(prontos, Hoje);

        Assert.Equal(4.5, e.MinutosPorLanche);
        Assert.Equal(10, e.PisoMinutos);   // pedido de 1 lanche levou 10 min
        Assert.Equal(3, e.PedidosConsiderados);
        Assert.False(e.SoDoDia);
    }

    [Fact]
    public void Previsao_soma_a_fila_com_os_lanches_do_pedido_novo_respeitando_o_piso()
    {
        Comanda[] comandas = [
            Pedido(1, Hoje.AddMinutes(-60), Hoje.AddMinutes(-50)),
            Pedido(4, Hoje.AddMinutes(-50), Hoje.AddMinutes(-30)),
            Pedido(5, Hoje.AddMinutes(-30), Hoje.AddMinutes(-15)),
            Pedido(3, Hoje.AddMinutes(-5)),   // na cozinha
            Pedido(2, Hoje.AddMinutes(-2)),   // na cozinha
        ];
        var e = TempoDeCozinha.Calcular(comandas, Hoje);

        Assert.Equal(5, e.LanchesNaFila);
        Assert.Equal(2, e.Fila.Count);
        Assert.Equal(27, e.PrevisaoMinutos(1));   // (5 + 1) × 4,5
        Assert.Equal(32, e.PrevisaoMinutos(2));   // (5 + 2) × 4,5 = 31,5 → 32

        var vazia = TempoDeCozinha.Calcular(comandas.Take(3), Hoje);
        Assert.Equal(10, vazia.PrevisaoMinutos(1));   // 4,5 min, mas um pedido nunca sai antes do piso
    }

    [Fact]
    public void Sem_pedidos_prontos_nao_ha_previsao()
    {
        var e = TempoDeCozinha.Calcular([Pedido(2, Hoje.AddMinutes(-3))], Hoje);
        Assert.Null(e.MinutosPorLanche);
        Assert.Null(e.PrevisaoMinutos(1));
        Assert.Equal(2, e.LanchesNaFila);
    }

    [Fact]
    public void Poucos_pedidos_recentes_usam_o_dia_todo()
    {
        Comanda[] comandas = [
            Pedido(2, Hoje.AddHours(-6), Hoje.AddHours(-6).AddMinutes(12)),
            Pedido(2, Hoje.AddMinutes(-20), Hoje.AddMinutes(-12)),
        ];
        var e = TempoDeCozinha.Calcular(comandas, Hoje);
        Assert.True(e.SoDoDia);
        Assert.Equal(2, e.PedidosConsiderados);
        Assert.Equal(5, e.MinutosPorLanche);   // (12 + 8) / 4
    }

    [Fact]
    public void Toque_por_engano_esquecido_e_de_ontem_ficam_fora_da_media()
    {
        Comanda[] comandas = [
            Pedido(1, Hoje.AddMinutes(-30), Hoje.AddMinutes(-30).AddSeconds(20)),   // marcou na hora: engano
            Pedido(1, Hoje.AddHours(-3).AddMinutes(-10), Hoje.AddMinutes(-10)),   // 3 h: esqueceram
            Pedido(1, Hoje.AddDays(-1), Hoje.AddDays(-1).AddMinutes(10)),          // ontem
            Pedido(2, Hoje.AddMinutes(-40), Hoje.AddMinutes(-26)),
        ];
        var e = TempoDeCozinha.Calcular(comandas, Hoje);
        Assert.Equal(1, e.PedidosConsiderados);
        Assert.Equal(7, e.MinutosPorLanche);
    }

    [Fact]
    public void Depois_da_meia_noite_os_pedidos_das_23h_ainda_contam()
    {
        var meiaNoiteEDez = new DateTime(2026, 12, 19, 0, 10, 0);
        var e = TempoDeCozinha.Calcular([Pedido(2, meiaNoiteEDez.AddMinutes(-40), meiaNoiteEDez.AddMinutes(-24))], meiaNoiteEDez);
        Assert.Equal(8, e.MinutosPorLanche);
    }

    [Fact]
    public void Envio_antigo_nao_marcado_sai_da_fila_e_comanda_cancelada_nao_conta()
    {
        var antigo = Pedido(2, Hoje.AddHours(-3));
        var cancelada = Pedido(3, Hoje.AddMinutes(-5));
        cancelada.Cancelar("desistiu", "Ana", Hoje);
        var e = TempoDeCozinha.Calcular([antigo, cancelada], Hoje);
        Assert.Empty(e.Fila);
        Assert.Equal(0, e.LanchesNaFila);
    }
}
