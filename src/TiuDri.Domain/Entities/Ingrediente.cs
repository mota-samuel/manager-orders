using TiuDri.Domain.Comum;
using TiuDri.Exception;

namespace TiuDri.Domain.Entities;

/// <summary>Ingrediente que compõe produtos e pode ser retirado ("sem cebola").</summary>
public class Ingrediente : Entidade
{
    private readonly List<ProdutoIngrediente> _produtos = [];

    public string Nome { get; private set; } = "";
    /// <summary>
    /// Quanto o ingrediente "vale" numa troca (tirar bacon e colocar ovo). Serve só de referência
    /// para o atendente decidir o preço; vazio = sem valor definido.
    /// </summary>
    public decimal? ValorTroca { get; private set; }
    /// <summary>
    /// Quanto o lanche fica mais barato por unidade tirada (ex.: hambúrguer R$ 8,00: tirar 1 do Duplo abate 8,
    /// tirar os 2 abate 16). Vazio = tirar não muda o preço (alface, tomate...).
    /// </summary>
    public decimal? DescontoAoTirar { get; private set; }
    public IReadOnlyCollection<ProdutoIngrediente> Produtos => _produtos;

    private Ingrediente() { }

    public Ingrediente(string nome, decimal? valorTroca = null, decimal? descontoAoTirar = null) => Atualizar(nome, valorTroca, descontoAoTirar);

    public void Atualizar(string nome, decimal? valorTroca, decimal? descontoAoTirar = null)
    {
        Nome = Guarda.Texto(nome, 60, MensagensDeErro.NOME_OBRIGATORIO);
        ValorTroca = valorTroca is { } v ? Guarda.Preco(v) : null;
        DescontoAoTirar = descontoAoTirar is { } d && d > 0 ? Guarda.Preco(d) : null;
    }
}
