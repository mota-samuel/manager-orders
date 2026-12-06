using TiuDri.Domain.Comum;
using TiuDri.Exception;

namespace TiuDri.Domain.Entities;

/// <summary>Ingrediente que compõe produtos e pode ser retirado ("sem cebola").</summary>
public class Ingrediente : Entidade
{
    private readonly List<Produto> _produtos = [];

    public string Nome { get; private set; } = "";
    /// <summary>
    /// Quanto o ingrediente "vale" numa troca (tirar bacon e colocar ovo). Serve só de referência
    /// para o atendente decidir o preço; vazio = sem valor definido.
    /// </summary>
    public decimal? ValorTroca { get; private set; }
    public IReadOnlyCollection<Produto> Produtos => _produtos;

    private Ingrediente() { }

    public Ingrediente(string nome, decimal? valorTroca = null) => Atualizar(nome, valorTroca);

    public void Atualizar(string nome, decimal? valorTroca)
    {
        Nome = Guarda.Texto(nome, 60, MensagensDeErro.NOME_OBRIGATORIO);
        ValorTroca = valorTroca is { } v ? Guarda.Preco(v) : null;
    }
}
