using TiuDri.Domain.Entities;
using TiuDri.Domain.Enums;
using TiuDri.Domain.ValueObjects;
using TiuDri.Exception.ExceptionBase;
using TiuDri.UnitTests.Utilitarios;

namespace TiuDri.UnitTests.Domain;

/// <summary>"Por itens" com quantidade: pagar 1 dos 2 X-Bacon lançados na mesma linha.</summary>
public class PagarParteDasUnidadesTests
{
    private static readonly DateTime Agora = new(2026, 12, 19, 20, 0, 0);
    private static PagamentoInformado Dinheiro(decimal v) => new(FormaPagamento.Dinheiro, v);

    /// <summary>2 X-Salada com bacon (19,90 + 4,00 = 23,90 cada) numa linha só, já na cozinha.</summary>
    private static (Comanda C, ItemComanda Item) DoisNaMesmaLinha()
    {
        var c = Criar.ComandaMesa();
        var item = c.AdicionarItem(Criar.XSalada(), new OpcoesDoItem(2, "bem passado", [1], [1], 0, false), "Ana", Agora);
        c.Salvar();
        c.EnviarPendentes(Agora);
        return (c, item);
    }

    [Fact]
    public void Paga_uma_unidade_e_a_outra_fica_em_aberto()
    {
        var (c, item) = DoisNaMesmaLinha();
        var total = item.Total;
        var parcial = c.ReceberItens([item.Id], 0, 0, [Dinheiro(30)], "Ana", Agora, new Dictionary<int, int> { [item.Id] = 1 });

        Assert.Equal(total / 2, parcial.Subtotal);
        Assert.Equal(StatusComanda.Aberta, c.Status);
        Assert.Equal(1, item.Quantidade);
        Assert.False(item.Pago);
        var paga = Assert.Single(c.Itens, i => i.Pago);
        Assert.Equal(1, paga.Quantidade);
        // A linha separada é igual à original: preço da época, tirados, adicionais, observação, envio.
        Assert.Equal(item.PrecoUnitarioFinal, paga.PrecoUnitarioFinal);
        Assert.Equal(item.SemIngredientes, paga.SemIngredientes);
        Assert.Equal(item.Adicionais.Select(a => a.Texto), paga.Adicionais.Select(a => a.Texto));
        Assert.Equal("bem passado", paga.Observacao);
        Assert.Equal(item.EnviadoEm, paga.EnviadoEm);
        Assert.Equal(total, c.Subtotal);   // a conta não muda, só divide a linha
        Assert.Equal(total / 2, c.Restante);
    }

    [Fact]
    public void Pagando_a_ultima_unidade_a_conta_fecha()
    {
        var (c, item) = DoisNaMesmaLinha();
        c.ReceberItens([item.Id], 0, 0, [Dinheiro(23.90m)], "Ana", Agora, new Dictionary<int, int> { [item.Id] = 1 });
        c.ReceberItens([item.Id], 0, 0, [Dinheiro(23.90m)], "Ana", Agora, new Dictionary<int, int> { [item.Id] = 1 });
        Assert.Equal(StatusComanda.Fechada, c.Status);
        Assert.All(c.Itens, i => Assert.True(i.Pago));
    }

    [Fact]
    public void Sem_quantidade_paga_a_linha_inteira_como_antes()
    {
        var (c, item) = DoisNaMesmaLinha();
        c.ReceberItens([item.Id], 0, 0, [Dinheiro(47.80m)], "Ana", Agora);
        Assert.Single(c.Itens);
        Assert.Equal(StatusComanda.Fechada, c.Status);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(3)]
    public void Quantidade_fora_do_item_e_recusada(int unidades)
    {
        var (c, item) = DoisNaMesmaLinha();
        Assert.Throws<RegraDeNegocioException>(() =>
            c.ReceberItens([item.Id], 0, 0, [Dinheiro(100)], "Ana", Agora, new Dictionary<int, int> { [item.Id] = unidades }));
        Assert.Single(c.Itens);
        Assert.Empty(c.Pagamentos);
    }

    [Fact]
    public void Conta_do_pix_por_itens_mostra_so_as_unidades_escolhidas_sem_mexer_na_comanda()
    {
        var (c, item) = DoisNaMesmaLinha();
        var conta = c.ItensParaConta([item.Id], new Dictionary<int, int> { [item.Id] = 1 });
        Assert.Equal(1, Assert.Single(conta).Quantidade);
        Assert.Equal(2, item.Quantidade);
        Assert.Single(c.Itens);
    }
}
