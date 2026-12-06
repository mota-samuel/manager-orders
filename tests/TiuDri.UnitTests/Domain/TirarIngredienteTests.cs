using TiuDri.Domain.Entities;
using TiuDri.Domain.ValueObjects;
using TiuDri.Exception.ExceptionBase;
using TiuDri.UnitTests.Utilitarios;

namespace TiuDri.UnitTests.Domain;

/// <summary>Hambúrguer Duplo: leva 2 hambúrgueres; tirar 1 ou os 2 abate o valor de cada um.</summary>
public class TirarIngredienteTests
{
    private static readonly DateTime Agora = new(2026, 12, 6, 20, 30, 0);
    private const int Hamburguer = 10, Queijo = 11, Alface = 12, Bacon = 1;

    private static Produto Duplo()
    {
        var p = new Produto("Hambúrguer Duplo", null, 32m, 1, true).ComId(40);
        p.DefinirIngredientes([
            (new Ingrediente("Hambúrguer", descontoAoTirar: 8m).ComId(Hamburguer), 2),
            (new Ingrediente("Queijo", descontoAoTirar: 3m).ComId(Queijo), 1),
            (new Ingrediente("Alface").ComId(Alface), 1),
        ]);
        p.DefinirAdicionais([new Adicional("Bacon", 4m, true).ComId(Bacon)]);
        return p;
    }

    private static OpcoesDoItem Sem(params int[] ids) => new(1, null, ids, []);

    [Fact]
    public void Tirar_1_dos_2_hamburgueres_abate_um_e_avisa_a_cozinha()
    {
        var item = Criar.ComandaMesa().AdicionarItem(Duplo(), Sem(Hamburguer), "Ana", Agora);
        Assert.Equal(["1 de 2 Hambúrguer"], item.SemIngredientes);
        Assert.Equal(8m, item.DescontoRetirada);
        Assert.Equal(24m, item.Total);
    }

    [Fact]
    public void Tirar_os_2_abate_os_dois_e_sai_so_o_nome()
    {
        var item = Criar.ComandaMesa().AdicionarItem(Duplo(), new OpcoesDoItem(2, null, [Hamburguer, Hamburguer], []), "Ana", Agora);
        Assert.Equal(["Hambúrguer"], item.SemIngredientes);
        Assert.Equal(16m, item.PrecoUnitarioFinal);
        Assert.Equal(32m, item.Total);   // 2 lanches
    }

    [Fact]
    public void Ingrediente_sem_desconto_nao_muda_o_preco()
    {
        var item = Criar.ComandaMesa().AdicionarItem(Duplo(), Sem(Alface), "Ana", Agora);
        Assert.Equal(["Alface"], item.SemIngredientes);
        Assert.Equal(32m, item.Total);
    }

    [Fact]
    public void Nao_tira_mais_do_que_o_lanche_leva()
    {
        Assert.Throws<RegraDeNegocioException>(() =>
            Criar.ComandaMesa().AdicionarItem(Duplo(), Sem(Hamburguer, Hamburguer, Hamburguer), "Ana", Agora));
        Assert.Throws<RegraDeNegocioException>(() =>
            Criar.ComandaMesa().AdicionarItem(Duplo(), Sem(Queijo, Queijo), "Ana", Agora));
    }

    [Fact]
    public void Tirar_com_desconto_e_por_adicional_nao_pede_avaliacao_de_troca()
    {
        var c = Criar.ComandaMesa();
        var item = c.AdicionarItem(Duplo(), new OpcoesDoItem(1, null, [Hamburguer], [Bacon]), "Ana", Agora);
        Assert.False(item.TemTroca);
        Assert.Equal(28m, item.Total);   // 32 − 8 + 4

        // Tirou alface (sem valor) e pôs bacon: continua sendo troca para o atendente avaliar.
        var troca = c.AdicionarItem(Duplo(), new OpcoesDoItem(1, null, [Alface], [Bacon], AjusteTroca: -4m), "Ana", Agora);
        Assert.True(troca.TemTroca);
        Assert.Equal(32m, troca.Total);
    }

    [Fact]
    public void Ao_editar_mantem_o_desconto_da_epoca()
    {
        var produto = Duplo();
        var c = Criar.ComandaMesa();
        var item = c.AdicionarItem(produto, Sem(Hamburguer), "Ana", Agora);

        // O cardápio mudou o desconto do hambúrguer; o pedido já feito não muda.
        produto.Ingredientes.First(i => i.IngredienteId == Hamburguer).Ingrediente.Atualizar("Hambúrguer", null, 10m);
        c.EditarItem(item.Id, produto, new OpcoesDoItem(2, null, [Hamburguer, Queijo], []));
        Assert.Equal(11m, item.DescontoRetirada);   // 8 (da época) + 3
        Assert.Equal(42m, item.Total);
    }

    [Fact]
    public void Desconto_nunca_deixa_o_lanche_negativo()
    {
        var p = new Produto("Pão com ovo", null, 5m, 1, true).ComId(41);
        p.DefinirIngredientes([(new Ingrediente("Ovo", descontoAoTirar: 4m).ComId(20), 2)]);
        var item = Criar.ComandaMesa().AdicionarItem(p, Sem(20, 20), "Ana", Agora);
        Assert.Equal(0m, item.Total);
    }

    [Fact]
    public void Quantidade_do_ingrediente_no_produto_vai_de_1_a_10()
    {
        var p = new Produto("X", null, 5m, 1, true);
        Assert.Throws<RegraDeNegocioException>(() => p.DefinirIngredientes([(new Ingrediente("Ovo").ComId(1), 0)]));
        Assert.Throws<RegraDeNegocioException>(() => p.DefinirIngredientes([(new Ingrediente("Ovo").ComId(1), 11)]));
        p.DefinirIngredientes([(new Ingrediente("Ovo").ComId(1), 3)]);
        Assert.Equal(3, p.QuantidadeDe(1));
    }
}
