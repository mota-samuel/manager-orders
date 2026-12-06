using TiuDri.Domain.Comum;
using TiuDri.Exception;

namespace TiuDri.Domain.Entities;

public class Categoria : Entidade
{
    private readonly List<Produto> _produtos = [];

    public string Nome { get; private set; } = "";
    public int Ordem { get; private set; }
    public bool Ativo { get; private set; } = true;
    public IReadOnlyCollection<Produto> Produtos => _produtos;

    private Categoria() { }

    public Categoria(string nome, int ordem, bool ativo) => Atualizar(nome, ordem, ativo);

    public void Atualizar(string nome, int ordem, bool ativo)
    {
        Nome = Guarda.Texto(nome, 60, MensagensDeErro.NOME_OBRIGATORIO);
        Ordem = ordem;
        Ativo = ativo;
    }
}
