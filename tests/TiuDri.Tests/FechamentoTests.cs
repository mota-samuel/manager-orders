using TiuDri.Web.Domain;
using Xunit;

namespace TiuDri.Tests;

public class FechamentoTests
{
    private static PagamentoInformado P(FormaPagamento f, decimal v) => new(f, v);

    [Fact]
    public void Dinheiro_com_troco()
    {
        var r = Fechamento.Calcular(23.90m, [P(FormaPagamento.Dinheiro, 50)]);
        Assert.True(r.Ok);
        Assert.Equal(26.10m, r.Troco);
        var p = Assert.Single(r.Pagamentos);
        Assert.Equal(23.90m, p.Valor);
        Assert.Equal(50m, p.ValorRecebido);
    }

    [Fact]
    public void Pagamento_misto_pix_e_dinheiro()
    {
        var r = Fechamento.Calcular(23.90m, [P(FormaPagamento.Pix, 10), P(FormaPagamento.Dinheiro, 20)]);
        Assert.True(r.Ok);
        Assert.Equal(6.10m, r.Troco);
        Assert.Equal(23.90m, r.Pagamentos.Sum(x => x.Valor));
        Assert.Equal(10m, r.Pagamentos.Single(x => x.Forma == FormaPagamento.Pix).Valor);
        Assert.Equal(13.90m, r.Pagamentos.Single(x => x.Forma == FormaPagamento.Dinheiro).Valor);
    }

    [Fact]
    public void Cartao_valor_exato_sem_troco()
    {
        var r = Fechamento.Calcular(40m, [P(FormaPagamento.Cartao, 25), P(FormaPagamento.Pix, 15)]);
        Assert.True(r.Ok);
        Assert.Equal(0m, r.Troco);
    }

    [Fact]
    public void Falta_dinheiro()
    {
        var r = Fechamento.Calcular(40m, [P(FormaPagamento.Pix, 30)]);
        Assert.False(r.Ok);
        Assert.Equal(10m, r.Falta);
    }

    [Fact]
    public void Pix_ou_cartao_acima_do_total_nao_gera_troco()
    {
        var r = Fechamento.Calcular(40m, [P(FormaPagamento.Cartao, 50)]);
        Assert.False(r.Ok);
        Assert.Contains("Só dinheiro", r.Erro);
    }

    [Fact]
    public void Troco_abatido_de_varios_pagamentos_em_dinheiro()
    {
        // Duas pessoas pagam em dinheiro: 10 + 20 para uma conta de 12 => troco 18.
        var r = Fechamento.Calcular(12m, [P(FormaPagamento.Dinheiro, 10), P(FormaPagamento.Dinheiro, 20)]);
        Assert.True(r.Ok);
        Assert.Equal(18m, r.Troco);
        Assert.Equal(12m, r.Pagamentos.Sum(x => x.Valor));
        Assert.Equal(30m, r.Pagamentos.Sum(x => x.ValorRecebido));
    }

    [Fact]
    public void Conta_zerada_fecha_sem_pagamento()
    {
        var r = Fechamento.Calcular(0m, []);
        Assert.True(r.Ok);
        Assert.Empty(r.Pagamentos);
    }

    [Fact]
    public void Valor_zero_ou_negativo_e_recusado()
    {
        Assert.False(Fechamento.Calcular(10m, [P(FormaPagamento.Pix, 0)]).Ok);
        Assert.False(Fechamento.Calcular(-1m, []).Ok);
    }

    [Fact]
    public void Total_do_item_inclui_adicionais_e_quantidade()
    {
        var item = new ItemComanda
        {
            PrecoUnitario = 19.90m, Quantidade = 2,
            Adicionais = [new ItemAdicional { Nome = "Bacon", Preco = 4m }],
        };
        Assert.Equal(47.80m, item.Total);
    }

    [Fact]
    public void Total_da_comanda_ignora_cancelados_e_aplica_taxa_e_desconto()
    {
        var c = new Comanda
        {
            TaxaServico = 2m, Desconto = 5m,
            Itens =
            [
                new ItemComanda { PrecoUnitario = 20m, Quantidade = 1, Status = StatusItem.Enviado },
                new ItemComanda { PrecoUnitario = 6m, Quantidade = 1, Status = StatusItem.Cancelado },
            ],
        };
        Assert.Equal(20m, c.Subtotal);
        Assert.Equal(17m, c.Total);
    }
}
