using TiuDri.Domain.Comum;
using TiuDri.Exception;

namespace TiuDri.Domain.Entities;

/// <summary>Ingrediente que compõe produtos e pode ser retirado ("sem cebola").</summary>
public class Ingrediente : Entidade
{
    private readonly List<Produto> _produtos = [];

    public string Nome { get; private set; } = "";
    public IReadOnlyCollection<Produto> Produtos => _produtos;

    private Ingrediente() { }

    public Ingrediente(string nome) => Renomear(nome);

    public void Renomear(string nome) => Nome = Guarda.Texto(nome, 60, MensagensDeErro.NOME_OBRIGATORIO);
}
