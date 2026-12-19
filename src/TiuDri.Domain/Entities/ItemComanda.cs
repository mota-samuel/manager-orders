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
    /// <summary>Texto do que foi tirado, como sai na cozinha: "Cebola", "1 de 2 Hambúrguer".</summary>
    public List<string> SemIngredientes { get; private set; } = [];
    /// <summary>O que foi tirado, com quantidade e desconto da época (itens antigos podem ter só <see cref="SemIngredientes"/>).</summary>
    public List<IngredienteRetirado> Retirados { get; private set; } = [];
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
    /// <summary>
    /// Exceção à forma de consumo da comanda (ex.: na mesa, um lanche para levar). Nulo = segue a comanda;
    /// use <see cref="Comanda.ConsumoDe"/> para saber a forma valendo.
    /// </summary>
    public FormaConsumo? Consumo { get; private set; }

    public StatusItem Status { get; private set; } = StatusItem.Pendente;
    public DateTime LancadoEm { get; private set; }
    public string LancadoPor { get; private set; } = "";
    public DateTime? EnviadoEm { get; private set; }
    /// <summary>Quando avisaram que ficou pronto (o tempo de cozinha é de <see cref="EnviadoEm"/> até aqui).</summary>
    public DateTime? ProntoEm { get; private set; }
    /// <summary>Lanche/porção enviado e ainda não pronto (bebida não conta: sai no balcão).</summary>
    public bool NaCozinha => Status == StatusItem.Enviado && !Bebida && ProntoEm == null;
    public DateTime? CanceladoEm { get; private set; }
    public string? CanceladoPor { get; private set; }
    /// <summary>Número do recebimento parcial que pagou este item; nulo = ainda em aberto.</summary>
    public int? Parcial { get; private set; }
    /// <summary>Lançado pelo próprio cliente no celular (QR Code da mesa): o atendente confere antes de enviar.</summary>
    public bool PeloCliente { get; private set; }
    public bool Pago => Parcial != null;

    public decimal ValorAdicionais => Adicionais.Sum(a => a.Total);
    /// <summary>Quanto fica mais barato por unidade pelo que foi tirado (nunca passa do preço do produto).</summary>
    public decimal DescontoRetirada => Math.Min(Retirados.Sum(r => r.ValorDesconto), PrecoUnitario);
    /// <summary>Preço de uma unidade: produto − tirados + adicionais + ajuste da troca.</summary>
    public decimal PrecoUnitarioFinal => PrecoUnitario - DescontoRetirada + ValorAdicionais + AjusteTroca;
    public decimal Total => PrecoUnitarioFinal * Quantidade;
    /// <summary>
    /// Tem troca quando o cliente tirou algum ingrediente e incluiu algum adicional. Se tudo o que tirou já tem
    /// desconto próprio (ex.: hambúrguer), o preço já está certo e não precisa o atendente avaliar.
    /// </summary>
    public bool TemTroca => SemIngredientes.Count > 0 && Adicionais.Count > 0
        && !(Retirados.Count == SemIngredientes.Count && Retirados.All(r => r.Desconto > 0));

    private ItemComanda() { }

    internal ItemComanda(Produto produto, OpcoesDoItem opcoes, string lancadoPor, DateTime agora, bool peloCliente = false,
        FormaConsumo consumoDaComanda = FormaConsumo.Aqui)
    {
        PeloCliente = peloCliente;
        if (!produto.Ativo) throw new RegraDeNegocioException(MensagensDeErro.PRODUTO_INATIVO);
        ProdutoId = produto.Id;
        NomeProduto = produto.Nome;
        // Preço livre: começa zerado e só vale o valor digitado (o preço do cadastro é só sugestão na tela).
        PrecoUnitario = produto.PrecoLivre ? 0 : produto.Preco;
        Bebida = produto.Categoria?.Bebida ?? false;
        LancadoPor = lancadoPor;
        LancadoEm = agora;
        AplicarOpcoes(produto, opcoes, consumoDaComanda);
    }

    internal void AplicarOpcoes(Produto produto, OpcoesDoItem opcoes, FormaConsumo consumoDaComanda = FormaConsumo.Aqui)
    {
        if (opcoes.Consumo is { } forma && !Enum.IsDefined(forma))
            throw new RegraDeNegocioException(MensagensDeErro.FORMA_CONSUMO_INVALIDA);
        if (opcoes.Quantidade is < 1 or > QuantidadeMaxima)
            throw new RegraDeNegocioException(MensagensDeErro.QUANTIDADE_INVALIDA);
        if (opcoes.SemIngredienteIds is { } sem && sem.Except(produto.Ingredientes.Select(i => i.IngredienteId)).Any())
            throw new RegraDeNegocioException(MensagensDeErro.INGREDIENTE_NAO_PERTENCE_AO_PRODUTO);
        // O mesmo id repetido = mais de uma unidade tirada (ex.: [hambúrguer, hambúrguer] = tira os 2 do Duplo).
        var tirar = (opcoes.SemIngredienteIds ?? []).GroupBy(id => id).ToDictionary(g => g.Key, g => g.Count());
        if (tirar.Any(t => t.Value > produto.QuantidadeDe(t.Key)))
            throw new RegraDeNegocioException(MensagensDeErro.RETIRADA_MAIOR_QUE_O_PRODUTO);
        if (opcoes.AdicionalIds is { } ads && ads.Except(produto.Adicionais.Select(a => a.Id)).Any())
            throw new RegraDeNegocioException(MensagensDeErro.ADICIONAL_NAO_PERMITIDO);
        // Igual aos ingredientes: o id repetido = mais de uma unidade (ex.: [ovo, ovo] = 2 ovos).
        var colocar = (opcoes.AdicionalIds ?? []).GroupBy(id => id).ToDictionary(g => g.Key, g => g.Count());
        if (colocar.Values.Any(n => n > ItemAdicional.QuantidadeMaxima))
            throw new RegraDeNegocioException(MensagensDeErro.QUANTIDADE_ADICIONAL_INVALIDA);

        if (produto.PrecoLivre)
        {
            // "Diversos": o atendente digita o valor; sem valor só na edição (mantém o que já estava).
            if (opcoes.Valor is decimal valor)
            {
                if (valor <= 0) throw new RegraDeNegocioException(MensagensDeErro.VALOR_DIVERSOS_OBRIGATORIO);
                PrecoUnitario = Guarda.Preco(valor);
            }
            else if (PrecoUnitario <= 0) throw new RegraDeNegocioException(MensagensDeErro.VALOR_DIVERSOS_OBRIGATORIO);
        }

        Quantidade = opcoes.Quantidade;
        Observacao = Guarda.TextoOpcional(opcoes.Observacao, 200);

        if (opcoes.SemIngredienteIds is not null)
        {
            var anteriores = Retirados;
            Retirados = produto.Ingredientes.Where(pi => tirar.ContainsKey(pi.IngredienteId)).OrderBy(pi => pi.Ingrediente.Nome)
                .Select(pi => new IngredienteRetirado(pi.Ingrediente.Nome, tirar[pi.IngredienteId], pi.Quantidade,
                    // Já estava tirado no item: mantém o desconto da época, como o preço dos adicionais.
                    anteriores.FirstOrDefault(r => r.Nome == pi.Ingrediente.Nome)?.Desconto ?? pi.Ingrediente.DescontoAoTirar ?? 0))
                .ToList();
            SemIngredientes = Retirados.Select(r => r.Texto).ToList();
        }

        if (opcoes.AdicionalIds is { } adIds)
        {
            var anteriores = Adicionais;
            Adicionais = produto.Adicionais.Where(a => colocar.ContainsKey(a.Id)).OrderBy(a => a.Nome)
                // Adicional que já estava no item mantém o preço cobrado na época.
                .Select(a => new ItemAdicional(a.Nome, anteriores.FirstOrDefault(x => x.Nome == a.Nome)?.Preco ?? a.Preco, colocar[a.Id]))
                .ToList();
        }

        AplicarAjusteTroca(opcoes.AjusteTroca);
        EntregarAgora = Bebida && (opcoes.EntregarAgora ?? EntregarAgora);
        // Só guarda quando é diferente da comanda: igual = volta a seguir a comanda.
        if (opcoes.Consumo is { } consumo) Consumo = consumo == consumoDaComanda ? null : consumo;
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
        if (PrecoUnitario - DescontoRetirada + ValorAdicionais + ajuste < 0) throw new RegraDeNegocioException(MensagensDeErro.AJUSTE_TROCA_PRECO_NEGATIVO);
        AjusteTroca = ajuste;
    }

    internal void MarcarEnviado(DateTime agora)
    {
        Status = StatusItem.Enviado;
        EnviadoEm = agora;
    }

    internal void MarcarPronto(DateTime agora) => ProntoEm = agora;

    /// <summary>Cópia idêntica (mesmo preço da época, opções, status e horários) com outra quantidade.</summary>
    internal ItemComanda CopiaCom(int quantidade) => new()
    {
        ComandaId = ComandaId, ProdutoId = ProdutoId, NomeProduto = NomeProduto, PrecoUnitario = PrecoUnitario, Quantidade = quantidade,
        Observacao = Observacao, SemIngredientes = [.. SemIngredientes],
        Retirados = Retirados.Select(r => new IngredienteRetirado(r.Nome, r.Quantidade, r.DeTotal, r.Desconto)).ToList(),
        Adicionais = Adicionais.Select(a => new ItemAdicional(a.Nome, a.Preco, a.Quantidade)).ToList(),
        AjusteTroca = AjusteTroca, Bebida = Bebida, EntregarAgora = EntregarAgora, Consumo = Consumo,
        Status = Status, LancadoEm = LancadoEm, LancadoPor = LancadoPor, EnviadoEm = EnviadoEm, ProntoEm = ProntoEm,
        Parcial = Parcial, PeloCliente = PeloCliente,
    };

    /// <summary>Tira <paramref name="quantidade"/> unidades deste item numa linha própria (ex.: pagar 1 dos 2 X-Bacon).</summary>
    internal ItemComanda Separar(int quantidade)
    {
        var parte = CopiaCom(quantidade);
        Quantidade -= quantidade;
        return parte;
    }

    internal void SeguirComanda() => Consumo = null;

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
        Retirados = Retirados.Select(r => new IngredienteRetirado(r.Nome, r.Quantidade, r.DeTotal, r.Desconto)).ToList(),
        Adicionais = Adicionais.Select(a => new ItemAdicional(a.Nome, a.Preco, a.Quantidade)).ToList(),
        AjusteTroca = AjusteTroca, Bebida = Bebida, EntregarAgora = EntregarAgora, Consumo = Consumo,
        Status = Status, LancadoEm = LancadoEm, LancadoPor = LancadoPor, EnviadoEm = EnviadoEm, Parcial = Parcial, PeloCliente = PeloCliente,
    };

    internal bool DiferenteDe(ItemComanda outro) =>
        Quantidade != outro.Quantidade || Observacao != outro.Observacao || Consumo != outro.Consumo
        || !SemIngredientes.SequenceEqual(outro.SemIngredientes)
        || !Adicionais.Select(a => a.Texto).SequenceEqual(outro.Adicionais.Select(a => a.Texto));
}
