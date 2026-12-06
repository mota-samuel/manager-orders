using TiuDri.Domain.Enums;
using TiuDri.Domain.Services.Fechamento;
using TiuDri.Domain.ValueObjects;

namespace TiuDri.UnitTests.Domain;

public class CalculadoraFechamentoTests
{
    private static PagamentoInformado P(FormaPagamento f, decimal v) => new(f, v);

    [Fact]
    public void Dinheiro_com_troco()
    {
        var r = CalculadoraFechamento.Calcular(23.90m, [P(FormaPagamento.Dinheiro, 50)]);
        Assert.True(r.Ok);
        Assert.Equal(26.10m, r.Troco);
        var p = Assert.Single(r.Pagamentos);
        Assert.Equal(23.90m, p.Valor);
        Assert.Equal(50m, p.ValorRecebido);
    }

    [Fact]
    public void Pagamento_misto_pix_e_dinheiro()
    {
        var r = CalculadoraFechamento.Calcular(23.90m, [P(FormaPagamento.Pix, 10), P(FormaPagamento.Dinheiro, 20)]);
        Assert.True(r.Ok);
        Assert.Equal(6.10m, r.Troco);
        Assert.Equal(23.90m, r.Pagamentos.Sum(x => x.Valor));
        Assert.Equal(13.90m, r.Pagamentos.Single(x => x.Forma == FormaPagamento.Dinheiro).Valor);
    }

    [Fact]
    public void Cartao_e_pix_no_valor_exato()
    {
        var r = CalculadoraFechamento.Calcular(40m, [P(FormaPagamento.Cartao, 25), P(FormaPagamento.Pix, 15)]);
        Assert.True(r.Ok);
        Assert.Equal(0m, r.Troco);
    }

    [Fact]
    public void Falta_dinheiro()
    {
        var r = CalculadoraFechamento.Calcular(40m, [P(FormaPagamento.Pix, 30)]);
        Assert.False(r.Ok);
        Assert.Equal(10m, r.Falta);
    }

    [Fact]
    public void Pix_ou_cartao_acima_do_total_nao_gera_troco()
    {
        var r = CalculadoraFechamento.Calcular(40m, [P(FormaPagamento.Cartao, 50)]);
        Assert.False(r.Ok);
        Assert.Contains("Só dinheiro", r.Erro);
    }

    [Fact]
    public void Troco_abatido_de_varios_pagamentos_em_dinheiro()
    {
        var r = CalculadoraFechamento.Calcular(12m, [P(FormaPagamento.Dinheiro, 10), P(FormaPagamento.Dinheiro, 20)]);
        Assert.True(r.Ok);
        Assert.Equal(18m, r.Troco);
        Assert.Equal(12m, r.Pagamentos.Sum(x => x.Valor));
        Assert.Equal(30m, r.Pagamentos.Sum(x => x.ValorRecebido));
    }

    [Fact]
    public void Conta_zerada_fecha_sem_pagamento() => Assert.True(CalculadoraFechamento.Calcular(0m, []).Ok);

    [Fact]
    public void Valor_zero_ou_desconto_maior_que_conta_sao_recusados()
    {
        Assert.False(CalculadoraFechamento.Calcular(10m, [P(FormaPagamento.Pix, 0)]).Ok);
        Assert.False(CalculadoraFechamento.Calcular(-1m, []).Ok);
    }
}
