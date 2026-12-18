using TiuDri.Application.Impressao;
using TiuDri.Domain.Entities;
using TiuDri.Domain.Enums;
using TiuDri.Domain.Impressao;
using TiuDri.Domain.ValueObjects;
using TiuDri.Exception.ExceptionBase;
using TiuDri.UnitTests.Utilitarios;

namespace TiuDri.UnitTests.Domain;

/// <summary>Cliente pede no balcão e já paga: o pedido vai para a cozinha no fechamento, com PAGO.</summary>
public class PagoAntesTests
{
    private static readonly DateTime Agora = new(2026, 12, 18, 19, 0, 0);
    private static string Texto(Cupom c) => string.Join("\n", c.Linhas.Select(l => l.Texto));
    private static readonly PagamentoInformado[] Cem = [new(FormaPagamento.Dinheiro, 100)];

    private static (Comanda Comanda, ItemComanda Item) BalcaoComItem()
    {
        var c = Comanda.Abrir(TipoComanda.Balcao, null, "João", "Ana", Agora, FormaConsumo.Levar);
        var item = c.AdicionarItem(Criar.XSalada(), new OpcoesDoItem(1, null, [], [], 0, false), "Ana", Agora);
        c.Salvar();
        return (c, item);
    }

    [Fact]
    public void Sem_avisar_continua_exigindo_enviar_antes_de_fechar()
    {
        var (c, _) = BalcaoComItem();
        Assert.Throws<RegraDeNegocioException>(() => c.Fechar(0, 0, Cem, "Ana", Agora));
        Assert.Equal(StatusComanda.Aberta, c.Status);
    }

    [Fact]
    public void Fechar_pagando_antes_envia_os_pendentes_e_fecha()
    {
        var (c, item) = BalcaoComItem();
        var enviados = c.Fechar(0, 0, Cem, "Ana", Agora, enviarPendentes: true);

        Assert.Equal([item], enviados);
        Assert.Equal(StatusItem.Enviado, item.Status);
        Assert.Equal(StatusComanda.Fechada, c.Status);
    }

    [Fact]
    public void Pagamento_que_nao_fecha_nao_envia_nada()
    {
        var (c, item) = BalcaoComItem();
        Assert.Throws<RegraDeNegocioException>(() =>
            c.Fechar(0, 0, [new PagamentoInformado(FormaPagamento.Pix, 1)], "Ana", Agora, enviarPendentes: true));
        Assert.Equal(StatusItem.Pendente, item.Status);
        Assert.Equal(StatusComanda.Aberta, c.Status);
    }

    [Fact]
    public void Cupom_da_cozinha_sai_com_pago_so_quando_ja_pagou()
    {
        var (c, item) = BalcaoComItem();
        Assert.DoesNotContain("PAGO", Texto(Documentos.PedidoCozinha(c, [item], "Ana", Agora, 48)));

        c.Fechar(0, 0, Cem, "Ana", Agora, enviarPendentes: true);
        var texto = Texto(Documentos.PedidoCozinha(c, [item], "Ana", Agora, 48));
        Assert.Contains("*** PAGO ***", texto);
        Assert.Contains("X-SALADA", texto.ToUpperInvariant());
        Assert.Contains("PAGO", Texto(Documentos.PedidoCozinha(c, [item], "Ana", Agora, 32)));   // papel 58 mm
    }
}
