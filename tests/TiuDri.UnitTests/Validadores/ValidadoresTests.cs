using TiuDri.Communication.Requests;
using TiuDri.Application.UseCases.Comandas.FecharComanda;
using TiuDri.Application.UseCases.Produtos.CriarProduto;
using TiuDri.Communication.Enums;
using TiuDri.Exception;

namespace TiuDri.UnitTests.Validadores;

public class ValidadoresTests
{
    [Fact]
    public void Produto_valido()
    {
        var r = new ProdutoValidator().Validate(new RequestProdutoJson("X-Bacon", null, 22m, 1, true, [], []));
        Assert.True(r.IsValid);
    }

    [Fact]
    public void Produto_sem_nome_preco_negativo_e_sem_categoria()
    {
        var r = new ProdutoValidator().Validate(new RequestProdutoJson("", null, -1m, 0, true, null, null));
        var erros = r.Errors.Select(e => e.ErrorMessage).ToList();
        Assert.Contains(MensagensDeErro.NOME_OBRIGATORIO, erros);
        Assert.Contains(MensagensDeErro.PRECO_NEGATIVO, erros);
        Assert.Contains(MensagensDeErro.CATEGORIA_OBRIGATORIA, erros);
    }

    [Fact]
    public void Fechamento_com_pagamento_zerado_ou_forma_invalida()
    {
        var r = new FecharComandaValidator().Validate(new RequestFecharComandaJson(0, 0,
            [new RequestPagamentoJson(FormaPagamento.Pix, 0), new RequestPagamentoJson((FormaPagamento)9, 10)]));
        var erros = r.Errors.Select(e => e.ErrorMessage).ToList();
        Assert.Contains(MensagensDeErro.PAGAMENTO_ZERADO, erros);
        Assert.Contains(MensagensDeErro.FORMA_PAGAMENTO_INVALIDA, erros);
    }
}
