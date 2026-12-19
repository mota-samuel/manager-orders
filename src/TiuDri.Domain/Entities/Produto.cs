using TiuDri.Domain.Comum;
using TiuDri.Exception;

namespace TiuDri.Domain.Entities;

public class Produto : Entidade
{
    private readonly List<ProdutoIngrediente> _ingredientes = [];
    private readonly List<Adicional> _adicionais = [];

    public string Nome { get; private set; } = "";
    public string? Descricao { get; private set; }
    public decimal Preco { get; private set; }
    public int CategoriaId { get; private set; }
    public Categoria? Categoria { get; private set; }
    public bool Ativo { get; private set; } = true;
    /// <summary>Valor digitado na hora de lançar (ex.: "Diversos"); <see cref="Preco"/> é só uma sugestão.</summary>
    public bool PrecoLivre { get; private set; }
    /// <summary>Ingredientes que podem ser retirados pelo cliente, com a quantidade de cada um.</summary>
    public IReadOnlyCollection<ProdutoIngrediente> Ingredientes => _ingredientes;
    /// <summary>Adicionais pagos permitidos neste produto.</summary>
    public IReadOnlyCollection<Adicional> Adicionais => _adicionais;

    private Produto() { }

    public Produto(string nome, string? descricao, decimal preco, int categoriaId, bool ativo, bool precoLivre = false)
        => Atualizar(nome, descricao, preco, categoriaId, ativo, precoLivre);

    public void Atualizar(string nome, string? descricao, decimal preco, int categoriaId, bool ativo, bool precoLivre = false)
    {
        PrecoLivre = precoLivre;
        Nome = Guarda.Texto(nome, 80, MensagensDeErro.NOME_OBRIGATORIO);
        Descricao = Guarda.TextoOpcional(descricao, 300);
        Preco = Guarda.Preco(preco);
        CategoriaId = categoriaId;
        Ativo = ativo;
    }

    /// <summary>Todos com quantidade 1.</summary>
    public void DefinirIngredientes(IEnumerable<Ingrediente> ingredientes) =>
        DefinirIngredientes(ingredientes.Select(i => (i, 1)));

    public void DefinirIngredientes(IEnumerable<(Ingrediente Ingrediente, int Quantidade)> ingredientes)
    {
        var novos = ingredientes.DistinctBy(x => x.Ingrediente.Id).ToList();
        // Atualiza no lugar (o banco já conhece os que continuam): só muda a quantidade, tira e põe o que mudou.
        _ingredientes.RemoveAll(atual => novos.All(n => n.Ingrediente.Id != atual.IngredienteId));
        foreach (var (ingrediente, quantidade) in novos)
        {
            var atual = _ingredientes.FirstOrDefault(i => i.IngredienteId == ingrediente.Id);
            if (atual is null) _ingredientes.Add(new ProdutoIngrediente(ingrediente, quantidade));
            else atual.MudarQuantidade(quantidade);
        }
    }

    /// <summary>Quantas unidades do ingrediente o produto leva (0 = não leva).</summary>
    public int QuantidadeDe(int ingredienteId) => _ingredientes.FirstOrDefault(i => i.IngredienteId == ingredienteId)?.Quantidade ?? 0;

    public void DefinirAdicionais(IEnumerable<Adicional> adicionais)
    {
        _adicionais.Clear();
        _adicionais.AddRange(adicionais.DistinctBy(a => a.Id));
    }
}
