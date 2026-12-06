using TiuDri.Domain.Entities;

namespace TiuDri.UnitTests.Utilitarios;

/// <summary>Monta entidades para testes (o Id normalmente vem do banco).</summary>
public static class Criar
{
    public static T ComId<T>(this T entidade, int id) where T : Entidade
    {
        typeof(Entidade).GetProperty(nameof(Entidade.Id))!.SetValue(entidade, id);
        return entidade;
    }

    public static Produto XSalada()
    {
        var p = new Produto("X-Salada", null, 19.90m, 1, true).ComId(10);
        p.DefinirIngredientes([new Ingrediente("Cebola").ComId(1), new Ingrediente("Tomate").ComId(2)]);
        p.DefinirAdicionais([new Adicional("Bacon", 4m, true).ComId(1)]);
        return p;
    }

    public static Produto ComCategoria(this Produto p, Categoria c)
    {
        typeof(Produto).GetProperty(nameof(Produto.Categoria))!.SetValue(p, c);
        return p;
    }

    public static Produto Refrigerante() => new Produto("Coca lata", null, 6m, 2, true).ComId(20);

    public static Comanda ComandaMesa(int mesa = 3) => Comanda.Abrir(TiuDri.Domain.Enums.TipoComanda.Mesa, mesa, "João", "Ana", new DateTime(2026, 12, 6, 20, 0, 0));

    /// <summary>Dá Ids aos itens, como o banco faria ao salvar.</summary>
    public static Comanda Salvar(this Comanda c)
    {
        var proximo = c.Itens.Select(i => i.Id).DefaultIfEmpty(100).Max() + 1;
        foreach (var i in c.Itens.Where(i => i.Id == 0).ToList()) i.ComId(proximo++);
        return c;
    }
}
