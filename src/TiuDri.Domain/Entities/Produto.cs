using TiuDri.Domain.Comum;
using TiuDri.Exception;

namespace TiuDri.Domain.Entities;

public class Produto : Entidade
{
    private readonly List<Ingrediente> _ingredientes = [];
    private readonly List<Adicional> _adicionais = [];

    public string Nome { get; private set; } = "";
    public string? Descricao { get; private set; }
    public decimal Preco { get; private set; }
    public int CategoriaId { get; private set; }
    public Categoria? Categoria { get; private set; }
    public bool Ativo { get; private set; } = true;
    /// <summary>Ingredientes que podem ser retirados pelo cliente.</summary>
    public IReadOnlyCollection<Ingrediente> Ingredientes => _ingredientes;
    /// <summary>Adicionais pagos permitidos neste produto.</summary>
    public IReadOnlyCollection<Adicional> Adicionais => _adicionais;

    private Produto() { }

    public Produto(string nome, string? descricao, decimal preco, int categoriaId, bool ativo)
        => Atualizar(nome, descricao, preco, categoriaId, ativo);

    public void Atualizar(string nome, string? descricao, decimal preco, int categoriaId, bool ativo)
    {
        Nome = Guarda.Texto(nome, 80, MensagensDeErro.NOME_OBRIGATORIO);
        Descricao = Guarda.TextoOpcional(descricao, 300);
        Preco = Guarda.Preco(preco);
        CategoriaId = categoriaId;
        Ativo = ativo;
    }

    public void DefinirIngredientes(IEnumerable<Ingrediente> ingredientes)
    {
        _ingredientes.Clear();
        _ingredientes.AddRange(ingredientes.DistinctBy(i => i.Id));
    }

    public void DefinirAdicionais(IEnumerable<Adicional> adicionais)
    {
        _adicionais.Clear();
        _adicionais.AddRange(adicionais.DistinctBy(a => a.Id));
    }
}
