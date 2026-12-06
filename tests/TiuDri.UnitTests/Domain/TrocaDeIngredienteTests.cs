using TiuDri.Domain.Entities;
using TiuDri.Domain.ValueObjects;
using TiuDri.Exception;
using TiuDri.Exception.ExceptionBase;
using TiuDri.UnitTests.Utilitarios;

namespace TiuDri.UnitTests.Domain;

/// <summary>Tira um ingrediente e põe um adicional: o atendente decide o ajuste no preço.</summary>
public class TrocaDeIngredienteTests
{
    private static readonly DateTime Agora = new(2026, 12, 6, 20, 30, 0);

    // X-Salada 19,90 com Cebola(1)/Tomate(2) retiráveis e Bacon(1) adicional de 4,00.
    private static OpcoesDoItem Troca(decimal? ajuste, int qtd = 1) => new(qtd, null, [1], [1], ajuste);

    [Fact]
    public void Sem_ajuste_cobra_os_adicionais_normalmente()
    {
        var item = Criar.ComandaMesa().AdicionarItem(Criar.XSalada(), Troca(0), "Ana", Agora);
        Assert.True(item.TemTroca);
        Assert.Equal(23.90m, item.PrecoUnitarioFinal);
    }

    [Fact]
    public void Ajuste_pode_manter_o_preco_ou_baixar_o_lanche()
    {
        var c = Criar.ComandaMesa();
        var mantem = c.AdicionarItem(Criar.XSalada(), Troca(-4m, qtd: 2), "Ana", Agora);
        var baixa = c.AdicionarItem(Criar.XSalada(), Troca(-6m), "Ana", Agora);

        Assert.Equal(19.90m, mantem.PrecoUnitarioFinal);
        Assert.Equal(39.80m, mantem.Total);
        Assert.Equal(17.90m, baixa.PrecoUnitarioFinal);
        Assert.Equal(57.70m, c.Total);
    }

    [Fact]
    public void Ajuste_nao_pode_aumentar_nem_deixar_preco_negativo()
    {
        var c = Criar.ComandaMesa();
        var e1 = Assert.Throws<RegraDeNegocioException>(() => c.AdicionarItem(Criar.XSalada(), Troca(1m), "Ana", Agora));
        Assert.Equal(MensagensDeErro.AJUSTE_TROCA_POSITIVO, e1.Message);
        var e2 = Assert.Throws<RegraDeNegocioException>(() => c.AdicionarItem(Criar.XSalada(), Troca(-30m), "Ana", Agora));
        Assert.Equal(MensagensDeErro.AJUSTE_TROCA_PRECO_NEGATIVO, e2.Message);
    }

    [Fact]
    public void Ajuste_so_vale_quando_ha_troca()
    {
        var c = Criar.ComandaMesa();
        var e = Assert.Throws<RegraDeNegocioException>(() =>
            c.AdicionarItem(Criar.XSalada(), new OpcoesDoItem(1, null, [], [1], -4m), "Ana", Agora));
        Assert.Equal(MensagensDeErro.AJUSTE_TROCA_SEM_TROCA, e.Message);
    }

    [Fact]
    public void Na_edicao_ajuste_nulo_mantem_e_desfazer_a_troca_zera()
    {
        var c = Criar.ComandaMesa();
        var item = c.AdicionarItem(Criar.XSalada(), Troca(-4m), "Ana", Agora);
        c.Salvar();

        c.EditarItem(item.Id, Criar.XSalada(), new OpcoesDoItem(3, "caprichado", null, null));
        Assert.Equal(-4m, item.AjusteTroca);

        c.EditarItem(item.Id, Criar.XSalada(), new OpcoesDoItem(1, null, [], null));
        Assert.Equal(0m, item.AjusteTroca);
        Assert.Equal(23.90m, item.PrecoUnitarioFinal);
    }

    [Fact]
    public void Mudar_so_o_ajuste_de_item_na_cozinha_nao_avisa_a_cozinha()
    {
        var c = Criar.ComandaMesa();
        var item = c.AdicionarItem(Criar.XSalada(), Troca(0), "Ana", Agora);
        c.Salvar();
        c.EnviarPendentes(Agora);

        var alteracao = c.EditarItem(item.Id, Criar.XSalada(), Troca(-4m));
        Assert.False(alteracao.AvisarCozinha);
        Assert.Equal(19.90m, item.PrecoUnitarioFinal);
    }

    [Fact]
    public void Ingrediente_guarda_valor_de_troca_opcional()
    {
        Assert.Equal(9m, new Ingrediente("Bacon", 9m).ValorTroca);
        Assert.Null(new Ingrediente("Vinagrete").ValorTroca);
        Assert.Throws<RegraDeNegocioException>(() => new Ingrediente("Bacon", -1m));
    }
}
