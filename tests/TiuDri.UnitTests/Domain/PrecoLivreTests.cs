using TiuDri.Domain.Entities;
using TiuDri.Domain.ValueObjects;
using TiuDri.Exception.ExceptionBase;
using TiuDri.UnitTests.Utilitarios;

namespace TiuDri.UnitTests.Domain;

/// <summary>Produto de preço livre ("Diversos"): o atendente digita o valor e uma observação.</summary>
public class PrecoLivreTests
{
    private static readonly DateTime Agora = new(2026, 12, 19, 20, 0, 0);
    private static Produto Diversos() => new Produto("Diversos", null, 0, 3, true, precoLivre: true).ComId(30);

    [Fact]
    public void Lanca_com_o_valor_digitado_e_a_observacao()
    {
        var c = Criar.ComandaMesa();
        var item = c.AdicionarItem(Diversos(), new OpcoesDoItem(2, "bala de goma", [], [], Valor: 2.50m), "Ana", Agora);
        Assert.Equal(2.50m, item.PrecoUnitario);
        Assert.Equal(5m, item.Total);
        Assert.Equal("bala de goma", item.Observacao);
    }

    [Theory]
    [InlineData(null)]
    [InlineData(0.0)]
    [InlineData(-1.0)]
    public void Sem_valor_ou_valor_zerado_e_recusado(double? valor)
    {
        var c = Criar.ComandaMesa();
        Assert.Throws<RegraDeNegocioException>(() =>
            c.AdicionarItem(Diversos(), new OpcoesDoItem(1, null, [], [], Valor: (decimal?)valor), "Ana", Agora));
    }

    [Fact]
    public void Na_edicao_sem_valor_mantem_e_com_valor_troca()
    {
        var c = Criar.ComandaMesa();
        var p = Diversos();
        var item = c.AdicionarItem(p, new OpcoesDoItem(1, "x", [], [], Valor: 10m), "Ana", Agora);
        c.Salvar();
        c.EditarItem(item.Id, p, new OpcoesDoItem(3, "x", null, null));
        Assert.Equal(10m, item.PrecoUnitario);
        c.EditarItem(item.Id, p, new OpcoesDoItem(3, "x", null, null, Valor: 12m));
        Assert.Equal(36m, item.Total);
    }

    [Fact]
    public void Produto_normal_ignora_o_valor_informado()
    {
        var c = Criar.ComandaMesa();
        var item = c.AdicionarItem(Criar.XSalada(), new OpcoesDoItem(1, null, [], [], Valor: 1m), "Ana", Agora);
        Assert.Equal(19.90m, item.PrecoUnitario);
    }
}
