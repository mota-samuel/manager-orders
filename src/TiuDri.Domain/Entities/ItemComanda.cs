using TiuDri.Domain.Comum;
using TiuDri.Domain.Enums;
using TiuDri.Domain.ValueObjects;
using TiuDri.Exception;
using TiuDri.Exception.ExceptionBase;

namespace TiuDri.Domain.Entities;

/// <summary>
/// Item de uma comanda. Faz parte do agregado <see cref="Comanda"/>: só é alterado por ela.
/// Nome e preço são copiados do produto, assim mudar o cardápio não altera pedidos antigos.
/// </summary>
public class ItemComanda : Entidade
{
    public const int QuantidadeMaxima = 99;

    public int ComandaId { get; private set; }
    public int ProdutoId { get; private set; }
    public string NomeProduto { get; private set; } = "";
    public decimal PrecoUnitario { get; private set; }
    public int Quantidade { get; private set; }
    public string? Observacao { get; private set; }
    public List<string> SemIngredientes { get; private set; } = [];
    public List<ItemAdicional> Adicionais { get; private set; } = [];

    public StatusItem Status { get; private set; } = StatusItem.Pendente;
    public DateTime LancadoEm { get; private set; }
    public string LancadoPor { get; private set; } = "";
    public DateTime? EnviadoEm { get; private set; }
    public DateTime? CanceladoEm { get; private set; }
    public string? CanceladoPor { get; private set; }

    public decimal PrecoUnitarioComAdicionais => PrecoUnitario + Adicionais.Sum(a => a.Preco);
    public decimal Total => PrecoUnitarioComAdicionais * Quantidade;

    private ItemComanda() { }

    internal ItemComanda(Produto produto, OpcoesDoItem opcoes, string lancadoPor, DateTime agora)
    {
        if (!produto.Ativo) throw new RegraDeNegocioException(MensagensDeErro.PRODUTO_INATIVO);
        ProdutoId = produto.Id;
        NomeProduto = produto.Nome;
        PrecoUnitario = produto.Preco;
        LancadoPor = lancadoPor;
        LancadoEm = agora;
        AplicarOpcoes(produto, opcoes);
    }

    internal void AplicarOpcoes(Produto produto, OpcoesDoItem opcoes)
    {
        if (opcoes.Quantidade is < 1 or > QuantidadeMaxima)
            throw new RegraDeNegocioException(MensagensDeErro.QUANTIDADE_INVALIDA);
        if (opcoes.SemIngredienteIds is { } sem && sem.Except(produto.Ingredientes.Select(i => i.Id)).Any())
            throw new RegraDeNegocioException(MensagensDeErro.INGREDIENTE_NAO_PERTENCE_AO_PRODUTO);
        if (opcoes.AdicionalIds is { } ads && ads.Except(produto.Adicionais.Select(a => a.Id)).Any())
            throw new RegraDeNegocioException(MensagensDeErro.ADICIONAL_NAO_PERMITIDO);

        Quantidade = opcoes.Quantidade;
        Observacao = Guarda.TextoOpcional(opcoes.Observacao, 200);

        if (opcoes.SemIngredienteIds is { } semIds)
            SemIngredientes = produto.Ingredientes.Where(i => semIds.Contains(i.Id))
                .OrderBy(i => i.Nome).Select(i => i.Nome).ToList();

        if (opcoes.AdicionalIds is { } adIds)
        {
            var anteriores = Adicionais;
            Adicionais = produto.Adicionais.Where(a => adIds.Contains(a.Id)).OrderBy(a => a.Nome)
                // Adicional que já estava no item mantém o preço cobrado na época.
                .Select(a => new ItemAdicional(a.Nome, anteriores.FirstOrDefault(x => x.Nome == a.Nome)?.Preco ?? a.Preco))
                .ToList();
        }
    }

    internal void MarcarEnviado(DateTime agora)
    {
        Status = StatusItem.Enviado;
        EnviadoEm = agora;
    }

    internal void Cancelar(string por, DateTime agora)
    {
        Status = StatusItem.Cancelado;
        CanceladoEm = agora;
        CanceladoPor = por;
    }

    /// <summary>Cópia do estado atual (para comparar antes/depois de uma alteração).</summary>
    internal ItemComanda Copiar() => new()
    {
        Id = Id, ComandaId = ComandaId, ProdutoId = ProdutoId, NomeProduto = NomeProduto,
        PrecoUnitario = PrecoUnitario, Quantidade = Quantidade, Observacao = Observacao,
        SemIngredientes = [.. SemIngredientes],
        Adicionais = Adicionais.Select(a => new ItemAdicional(a.Nome, a.Preco)).ToList(),
        Status = Status, LancadoEm = LancadoEm, LancadoPor = LancadoPor, EnviadoEm = EnviadoEm,
    };

    internal bool DiferenteDe(ItemComanda outro) =>
        Quantidade != outro.Quantidade || Observacao != outro.Observacao
        || !SemIngredientes.SequenceEqual(outro.SemIngredientes)
        || !Adicionais.Select(a => a.Nome).SequenceEqual(outro.Adicionais.Select(a => a.Nome));
}
