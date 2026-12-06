using TiuDri.Domain.Comum;
using TiuDri.Exception;

namespace TiuDri.Domain.Entities;

/// <summary>Adicional pago que pode ser incluído em produtos ("+ bacon").</summary>
public class Adicional : Entidade
{
    private readonly List<Produto> _produtos = [];

    public string Nome { get; private set; } = "";
    public decimal Preco { get; private set; }
    public bool Ativo { get; private set; } = true;
    public IReadOnlyCollection<Produto> Produtos => _produtos;

    private Adicional() { }

    public Adicional(string nome, decimal preco, bool ativo) => Atualizar(nome, preco, ativo);

    public void Atualizar(string nome, decimal preco, bool ativo)
    {
        Nome = Guarda.Texto(nome, 60, MensagensDeErro.NOME_OBRIGATORIO);
        Preco = Guarda.Preco(preco);
        Ativo = ativo;
    }
}
