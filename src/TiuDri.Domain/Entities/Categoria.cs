using TiuDri.Domain.Comum;
using TiuDri.Exception;

namespace TiuDri.Domain.Entities;

public class Categoria : Entidade
{
    private readonly List<Produto> _produtos = [];

    public string Nome { get; private set; } = "";
    public int Ordem { get; private set; }
    public bool Ativo { get; private set; } = true;
    /// <summary>Categoria de bebidas: ao lançar, o atendente escolhe se entrega agora ou junto com o lanche.</summary>
    public bool Bebida { get; private set; }
    public IReadOnlyCollection<Produto> Produtos => _produtos;

    private Categoria() { }

    public Categoria(string nome, int ordem, bool ativo, bool bebida = false) => Atualizar(nome, ordem, ativo, bebida);

    public void Atualizar(string nome, int ordem, bool ativo, bool bebida)
    {
        Bebida = bebida;
        Nome = Guarda.Texto(nome, 60, MensagensDeErro.NOME_OBRIGATORIO);
        Ordem = ordem;
        Ativo = ativo;
    }
}
