using TiuDri.Domain.Entities;
using TiuDri.Domain.ValueObjects;
using TiuDri.Exception.ExceptionBase;
using TiuDri.UnitTests.Utilitarios;

namespace TiuDri.UnitTests.Domain;

/// <summary>Mais de uma unidade do mesmo adicional: 2 ovos, 2 salsichas.</summary>
public class AdicionalEmDobroTests
{
    private static readonly DateTime Agora = new(2026, 12, 6, 20, 30, 0);
    private const int Ovo = 1, Salsicha = 2;

    private static Produto XBurguer()
    {
        var p = new Produto("X-Burguer", null, 20m, 1, true).ComId(50);
        p.DefinirAdicionais([new Adicional("Ovo", 3m, true).ComId(Ovo), new Adicional("Salsicha", 4m, true).ComId(Salsicha)]);
        return p;
    }

    [Fact]
    public void Dois_ovos_cobram_duas_vezes()
    {
        var item = Criar.ComandaMesa().AdicionarItem(XBurguer(), new OpcoesDoItem(2, null, [], [Ovo, Ovo, Salsicha]), "Ana", Agora);
        Assert.Equal(2, item.Adicionais.First(a => a.Nome == "Ovo").Quantidade);
        Assert.Equal(["2x Ovo", "Salsicha"], item.Adicionais.Select(a => a.Texto));
        Assert.Equal(30m, item.PrecoUnitarioFinal);   // 20 + 2×3 + 4
        Assert.Equal(60m, item.Total);
    }

    [Fact]
    public void No_maximo_10_de_cada()
    {
        Assert.Throws<RegraDeNegocioException>(() =>
            Criar.ComandaMesa().AdicionarItem(XBurguer(), new OpcoesDoItem(1, null, [], Enumerable.Repeat(Ovo, 11).ToArray()), "Ana", Agora));
    }

    [Fact]
    public void Mudar_so_a_quantidade_do_adicional_conta_como_alteracao_e_mantem_o_preco()
    {
        var produto = XBurguer();
        var c = Criar.ComandaMesa();
        var item = c.AdicionarItem(produto, new OpcoesDoItem(1, null, [], [Ovo]), "Ana", Agora);
        c.EnviarPendentes(Agora);

        produto.Adicionais.First(a => a.Id == Ovo).Atualizar("Ovo", 5m, true);   // o ovo ficou mais caro no cardápio
        var alteracao = c.EditarItem(item.Id, produto, new OpcoesDoItem(1, null, [], [Ovo, Ovo]));
        Assert.True(alteracao.AvisarCozinha);   // já estava na cozinha: sai aviso de ALTERAÇÃO
        Assert.Equal(26m, item.Total);   // 20 + 2×3 (preço da época)
    }
}
