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
    /// <summary>
    /// Ajuste por unidade decidido pelo atendente quando o cliente troca ingrediente por adicional
    /// (ex.: tira bacon e põe ovo). Sempre zero ou negativo: abate parte (ou todo) o valor dos adicionais,
    /// podendo até baixar o preço do lanche.
    /// </summary>
    public decimal AjusteTroca { get; private set; }
    /// <summary>O produto é bebida (copiado da categoria no lançamento, como nome e preço).</summary>
    public bool Bebida { get; private set; }
    /// <summary>Bebida que o cliente quer agora: sai num cupom próprio, sem esperar o lanche.</summary>
    public bool EntregarAgora { get; private set; }

    public StatusItem Status { get; private set; } = StatusItem.Pendente;
    public DateTime LancadoEm { get; private set; }
    public string LancadoPor { get; private set; } = "";
    public DateTime? EnviadoEm { get; private set; }
    public DateTime? CanceladoEm { get; private set; }
    public string? CanceladoPor { get; private set; }
    /// <summary>Número do recebimento parcial que pagou este item; nulo = ainda em aberto.</summary>
    public int? Parcial { get; private set; }
    /// <summary>Lançado pelo próprio cliente no celular (QR Code da mesa): o atendente confere antes de enviar.</summary>
    public bool PeloCliente { get; private set; }
    public bool Pago => Parcial != null;

    public decimal ValorAdicionais => Adicionais.Sum(a => a.Preco);
    /// <summary>Preço de uma unidade: produto + adicionais + ajuste da troca.</summary>
    public decimal PrecoUnitarioFinal => PrecoUnitario + ValorAdicionais + AjusteTroca;
    public decimal Total => PrecoUnitarioFinal * Quantidade;
    /// <summary>Tem troca quando o cliente tirou algum ingrediente e incluiu algum adicional.</summary>
    public bool TemTroca => SemIngredientes.Count > 0 && Adicionais.Count > 0;

    private ItemComanda() { }

    internal ItemComanda(Produto produto, OpcoesDoItem opcoes, string lancadoPor, DateTime agora, bool peloCliente = false)
    {
        PeloCliente = peloCliente;
        if (!produto.Ativo) throw new RegraDeNegocioException(MensagensDeErro.PRODUTO_INATIVO);
        ProdutoId = produto.Id;
        NomeProduto = produto.Nome;
        PrecoUnitario = produto.Preco;
        Bebida = produto.Categoria?.Bebida ?? false;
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

        AplicarAjusteTroca(opcoes.AjusteTroca);
        EntregarAgora = Bebida && (opcoes.EntregarAgora ?? EntregarAgora);
    }

    private void AplicarAjusteTroca(decimal? informado)
    {
        if (!TemTroca)
        {
            if (informado is { } a && a != 0) throw new RegraDeNegocioException(MensagensDeErro.AJUSTE_TROCA_SEM_TROCA);
            AjusteTroca = 0;
            return;
        }
        var ajuste = Math.Round(informado ?? AjusteTroca, 2);
        if (ajuste > 0) throw new RegraDeNegocioException(MensagensDeErro.AJUSTE_TROCA_POSITIVO);
        if (PrecoUnitario + ValorAdicionais + ajuste < 0) throw new RegraDeNegocioException(MensagensDeErro.AJUSTE_TROCA_PRECO_NEGATIVO);
        AjusteTroca = ajuste;
    }

    internal void MarcarEnviado(DateTime agora)
    {
        Status = StatusItem.Enviado;
        EnviadoEm = agora;
    }

    internal void MarcarPago(int parcial) => Parcial = parcial;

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
        AjusteTroca = AjusteTroca, Bebida = Bebida, EntregarAgora = EntregarAgora,
        Status = Status, LancadoEm = LancadoEm, LancadoPor = LancadoPor, EnviadoEm = EnviadoEm, Parcial = Parcial, PeloCliente = PeloCliente,
    };

    internal bool DiferenteDe(ItemComanda outro) =>
        Quantidade != outro.Quantidade || Observacao != outro.Observacao
        || !SemIngredientes.SequenceEqual(outro.SemIngredientes)
        || !Adicionais.Select(a => a.Nome).SequenceEqual(outro.Adicionais.Select(a => a.Nome));
}
