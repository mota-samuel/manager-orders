using TiuDri.Application.Impressao;
using TiuDri.Domain.Comum;
using TiuDri.Domain.Entities;
using TiuDri.Domain.Enums;
using TiuDri.Domain.Impressao;
using TiuDri.Domain.ValueObjects;
using TiuDri.Exception;
using TiuDri.Exception.ExceptionBase;
using TiuDri.UnitTests.Utilitarios;

namespace TiuDri.UnitTests.Domain;

/// <summary>Dividir a conta por pessoas e receber só os itens escolhidos (cada um paga o seu).</summary>
public class DividirContaTests
{
    private static readonly DateTime Agora = new(2026, 12, 6, 21, 0, 0);
    private static PagamentoInformado Dinheiro(decimal v) => new(FormaPagamento.Dinheiro, v);
    private static PagamentoInformado Pix(decimal v) => new(FormaPagamento.Pix, v);

    /// <summary>Mesa com 2 X-Salada (19,90 cada, itens separados) e 1 refrigerante (6,00), tudo na cozinha.</summary>
    private static (Comanda C, ItemComanda Lanche1, ItemComanda Lanche2, ItemComanda Refri) Mesa()
    {
        var c = Criar.ComandaMesa();
        var l1 = c.AdicionarItem(Criar.XSalada(), new OpcoesDoItem(1, null, null, null), "Ana", Agora);
        var l2 = c.AdicionarItem(Criar.XSalada(), new OpcoesDoItem(1, null, null, null), "Ana", Agora);
        var r = c.AdicionarItem(Criar.Refrigerante(), new OpcoesDoItem(1, null, null, null), "Ana", Agora);
        c.Salvar();
        c.EnviarPendentes(Agora);
        return (c, l1, l2, r);
    }

    [Theory]
    [InlineData(100, 3, "2x33,33|1x33,34")]
    [InlineData(90, 3, "3x30,00")]
    [InlineData(0.05, 2, "1x0,02|1x0,03")]
    [InlineData(10, 1, "1x10,00")]
    public void Divide_sem_perder_centavo(decimal total, int pessoas, string esperado)
    {
        var partes = Divisao.Dividir(total, pessoas);
        Assert.Equal(esperado, string.Join("|", partes.Select(p => $"{p.Pessoas}x{p.Valor:0.00}".Replace('.', ','))));
        Assert.Equal(total, partes.Sum(p => p.Pessoas * p.Valor));
    }

    [Fact]
    public void Recebe_so_os_itens_escolhidos_e_comanda_segue_aberta()
    {
        var (c, l1, _, r) = Mesa();
        var parcial = c.ReceberItens([l1.Id, r.Id], 0, 2.59m, [Dinheiro(30)], "Ana", Agora);

        Assert.Equal(1, parcial.Numero);
        Assert.Equal(25.90m, parcial.Subtotal);
        Assert.Equal(28.49m, parcial.Total);
        Assert.Equal(1.51m, parcial.Troco);
        Assert.True(l1.Pago && r.Pago);
        Assert.Equal(StatusComanda.Aberta, c.Status);
        Assert.Equal(19.90m, c.SubtotalEmAberto);
        Assert.Equal(19.90m, c.Restante);
        Assert.Equal(28.49m, Assert.Single(c.Pagamentos, p => p.Parcial == 1).Valor);
    }

    [Fact]
    public void Fechamento_cobra_so_o_que_falta_e_soma_tudo_no_total()
    {
        var (c, l1, _, r) = Mesa();
        c.ReceberItens([l1.Id, r.Id], 0, 0, [Pix(25.90m)], "Ana", Agora);

        var erro = Assert.Throws<RegraDeNegocioException>(() => c.Fechar(0, 0, [Pix(25.90m)], "Ana", Agora));
        Assert.Contains("Pix/cartão", erro.Message);

        c.Fechar(desconto: 1.90m, taxaServico: 0, [Dinheiro(20)], "Bia", Agora);
        Assert.Equal(StatusComanda.Fechada, c.Status);
        Assert.Equal(2m, c.Troco);
        Assert.Equal(43.90m, c.Total);
        Assert.Equal(43.90m, c.Pagamentos.Sum(p => p.Valor));
    }

    [Fact]
    public void Pagando_o_ultimo_item_a_comanda_fecha_sozinha()
    {
        var (c, l1, l2, r) = Mesa();
        c.ReceberItens([l1.Id], 0, 0, [Pix(19.90m)], "Ana", Agora);
        c.ReceberItens([l2.Id, r.Id], 0, 0, [Dinheiro(50)], "Bia", Agora);

        Assert.Equal(StatusComanda.Fechada, c.Status);
        Assert.Equal("Bia", c.FechadaPor);
        Assert.Equal(24.10m, c.Troco);
        Assert.Equal(2, c.Parciais.Count);
        Assert.Equal(0m, c.Restante);
    }

    [Fact]
    public void Item_pendente_cancelado_ou_ja_pago_nao_pode_ser_recebido()
    {
        var (c, l1, l2, r) = Mesa();
        var novo = c.AdicionarItem(Criar.Refrigerante(), new OpcoesDoItem(1, null, null, null), "Ana", Agora);
        c.Salvar();
        c.RemoverItem(l2.Id, "Ana", Agora);
        c.ReceberItens([l1.Id], 0, 0, [Pix(19.90m)], "Ana", Agora);

        Assert.Equal(MensagensDeErro.ITEM_SELECIONADO_NAO_ENVIADO,
            Assert.Throws<RegraDeNegocioException>(() => c.ReceberItens([novo.Id], 0, 0, [Pix(6)], "Ana", Agora)).Message);
        Assert.Equal(MensagensDeErro.ITEM_CANCELADO,
            Assert.Throws<RegraDeNegocioException>(() => c.ReceberItens([l2.Id], 0, 0, [Pix(6)], "Ana", Agora)).Message);
        Assert.Equal(MensagensDeErro.ITEM_JA_PAGO,
            Assert.Throws<RegraDeNegocioException>(() => c.ReceberItens([l1.Id], 0, 0, [Pix(6)], "Ana", Agora)).Message);
        Assert.Equal(MensagensDeErro.NENHUM_ITEM_SELECIONADO,
            Assert.Throws<RegraDeNegocioException>(() => c.ReceberItens([], 0, 0, [Pix(6)], "Ana", Agora)).Message);
        Assert.False(r.Pago);
    }

    [Fact]
    public void Pagamento_insuficiente_nao_marca_nada()
    {
        var (c, l1, _, _) = Mesa();
        Assert.Throws<RegraDeNegocioException>(() => c.ReceberItens([l1.Id], 0, 0, [Dinheiro(10)], "Ana", Agora));
        Assert.False(l1.Pago);
        Assert.Empty(c.Parciais);
        Assert.Empty(c.Pagamentos);
    }

    [Fact]
    public void Item_pago_nao_pode_ser_editado_removido_nem_a_comanda_cancelada()
    {
        var (c, l1, _, _) = Mesa();
        c.ReceberItens([l1.Id], 0, 0, [Pix(19.90m)], "Ana", Agora);

        Assert.Throws<RegraDeNegocioException>(() => c.RemoverItem(l1.Id, "Ana", Agora));
        Assert.Throws<RegraDeNegocioException>(() => c.EditarItem(l1.Id, Criar.XSalada(), new OpcoesDoItem(2, null, null, null)));
        Assert.Equal(MensagensDeErro.COMANDA_COM_RECEBIMENTO_PARCIAL,
            Assert.Throws<RegraDeNegocioException>(() => c.Cancelar(null, "Ana", Agora)).Message);
    }

    [Fact]
    public void Cupons_mostram_parcial_o_que_falta_e_a_divisao()
    {
        var (c, l1, _, r) = Mesa();
        var parcial = c.ReceberItens([l1.Id], 0, 0, [Dinheiro(20)], "Ana", Agora);
        var cfg = Configuracao.Padrao();

        var recibo = Documentos.ComprovanteParcial(c, parcial, cfg, 32).ParaTexto();
        Assert.Contains("PAGAMENTO PARCIAL #1", recibo);
        Assert.DoesNotContain("Coca", recibo);
        Assert.Contains("TROCO", recibo);
        Assert.Contains("Ainda em aberto na comanda", recibo);

        var pre = Documentos.PreConta(c, cfg, "Ana", Agora, 32, pessoas: 3).ParaTexto();
        Assert.Contains("(JÁ PAGO)", pre);
        Assert.Contains("FALTA PAGAR", pre);
        Assert.Contains("DIVIDIDO POR 3 PESSOAS", pre);
        Assert.Contains("2 pessoas pagam", pre);   // 25,90 / 3 = 8,63 + 8,63 + 8,64

        c.Fechar(0, 0, [Pix(25.90m)], "Ana", Agora);
        var comp = Documentos.Comprovante(c, cfg, Agora, 48).ParaTexto();
        Assert.Contains("Pago parcial 1", comp);
        Assert.Contains("PAGO NO FECHAMENTO", comp);
        Assert.All(pre.Split('\n'), l => Assert.True(l.TrimEnd('\r').Length <= 32, l));
    }
}
