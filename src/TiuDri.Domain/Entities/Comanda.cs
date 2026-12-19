using TiuDri.Domain.Comum;
using TiuDri.Domain.Enums;
using TiuDri.Domain.Services.Fechamento;
using TiuDri.Domain.ValueObjects;
using TiuDri.Exception;
using TiuDri.Exception.ExceptionBase;

namespace TiuDri.Domain.Entities;

public record AlteracaoDeItem(ItemComanda Antes, ItemComanda Depois, bool AvisarCozinha);
public record RemocaoDeItem(ItemComanda Item, bool AvisarCozinha);
/// <summary>
/// A comanda saiu de um lugar e foi para outro ("MESA 4" → "MESA 7", "MESA 2" → "BALCÃO") ou, no mesmo lugar,
/// mudou a forma de consumo ("COMER AQUI" → "PARA LEVAR": <paramref name="MudouLugar"/> falso).
/// </summary>
public record MudancaDeLocal(string De, string Para, bool MudouLugar = true);

/// <summary>
/// Raiz do agregado de pedido: itens e pagamentos só mudam por aqui, garantindo as regras
/// (comanda aberta, item na cozinha gera aviso, só fecha com tudo enviado, troco, etc.).
/// </summary>
public class Comanda : Entidade
{
    private readonly List<ItemComanda> _itens = [];
    private readonly List<Pagamento> _pagamentos = [];
    private readonly List<RecebimentoParcial> _parciais = [];

    public TipoComanda Tipo { get; private set; }
    public int? Mesa { get; private set; }
    /// <summary>Nome do cliente ou identificação livre ("João", "moto azul"...).</summary>
    public string? Cliente { get; private set; }
    /// <summary>Forma de consumo da comanda; cada item pode ter a sua (<see cref="ItemComanda.Consumo"/>).</summary>
    public FormaConsumo Consumo { get; private set; }
    public StatusComanda Status { get; private set; } = StatusComanda.Aberta;

    public DateTime AbertaEm { get; private set; }
    public string AbertaPor { get; private set; } = "";
    public DateTime? FechadaEm { get; private set; }
    public string? FechadaPor { get; private set; }
    public DateTime? CanceladaEm { get; private set; }
    public string? CanceladaPor { get; private set; }
    public string? MotivoCancelamento { get; private set; }

    public decimal TaxaServico { get; private set; }
    public decimal Desconto { get; private set; }
    public decimal Troco { get; private set; }

    public IReadOnlyCollection<ItemComanda> Itens => _itens;
    public IReadOnlyCollection<Pagamento> Pagamentos => _pagamentos;
    public IReadOnlyCollection<RecebimentoParcial> Parciais => _parciais;

    public IEnumerable<ItemComanda> ItensAtivos => _itens.Where(i => i.Status != StatusItem.Cancelado);
    public IEnumerable<ItemComanda> ItensPendentes => _itens.Where(i => i.Status == StatusItem.Pendente).OrderBy(i => i.Id);
    /// <summary>Pedidos feitos pelo cliente no celular que o atendente ainda não conferiu/enviou.</summary>
    public IEnumerable<ItemComanda> ItensDoClienteAConferir => ItensPendentes.Where(i => i.PeloCliente);
    public IEnumerable<ItemComanda> ItensEnviados => _itens.Where(i => i.Status == StatusItem.Enviado).OrderBy(i => i.Id);
    public decimal Subtotal => ItensAtivos.Sum(i => i.Total);
    /// <summary>Taxa e desconto acumulam: os dos recebimentos parciais mais os do fechamento.</summary>
    public decimal Total => Subtotal + TaxaServico - Desconto;
    /// <summary>Itens ainda não pagos (inclui os pendentes de envio).</summary>
    public IEnumerable<ItemComanda> ItensEmAberto => ItensAtivos.Where(i => !i.Pago);
    public decimal SubtotalEmAberto => ItensEmAberto.Sum(i => i.Total);
    public decimal JaRecebido => _parciais.Sum(p => p.Total);
    /// <summary>O que falta pagar (antes da taxa/desconto do fechamento).</summary>
    public decimal Restante => Total - JaRecebido;
    public string Identificacao =>
        (Tipo == TipoComanda.Mesa ? $"Mesa {Mesa}" : "Balcão")
        + (string.IsNullOrWhiteSpace(Cliente) ? "" : $" - {Cliente}");

    private Comanda() { }

    public static Comanda Abrir(TipoComanda tipo, int? mesa, string? cliente, string abertaPor, DateTime agora,
        FormaConsumo consumo = FormaConsumo.Aqui)
    {
        var c = new Comanda { AbertaPor = abertaPor, AbertaEm = agora };
        c.DefinirLocal(tipo, mesa, cliente, consumo);
        return c;
    }

    /// <summary>
    /// Muda mesa/tipo/cliente/forma de consumo (nula = mantém). Devolve a mudança (para avisar cozinha e balcão)
    /// ou nulo se só mudou o nome.
    /// </summary>
    public MudancaDeLocal? AlterarLocal(TipoComanda tipo, int? mesa, string? cliente, FormaConsumo? consumo = null)
    {
        GarantirAberta();
        var (lugarAntes, consumoAntes) = (Local, Consumo);
        DefinirLocal(tipo, mesa, cliente, consumo ?? Consumo);
        // Item que era exceção e ficou igual à comanda volta a segui-la; os demais seguem a nova forma.
        foreach (var item in _itens.Where(i => i.Consumo == Consumo)) item.SeguirComanda();
        if (lugarAntes != Local) return new MudancaDeLocal(lugarAntes, Local);
        return consumoAntes == Consumo ? null : new MudancaDeLocal(Rotulos.De(consumoAntes), Rotulos.De(Consumo), MudouLugar: false);
    }

    /// <summary>"MESA 4" ou "BALCÃO", como sai nos cupons.</summary>
    public string Local => Tipo == TipoComanda.Mesa ? $"MESA {Mesa}" : "BALCÃO";

    /// <summary>A forma de consumo valendo para o item: a dele, se tiver, senão a da comanda.</summary>
    public FormaConsumo ConsumoDe(ItemComanda item) => item.Consumo ?? Consumo;

    private void DefinirLocal(TipoComanda tipo, int? mesa, string? cliente, FormaConsumo consumo)
    {
        if (!Enum.IsDefined(tipo)) throw new RegraDeNegocioException(MensagensDeErro.TIPO_COMANDA_INVALIDO);
        if (!Enum.IsDefined(consumo)) throw new RegraDeNegocioException(MensagensDeErro.FORMA_CONSUMO_INVALIDA);
        Tipo = tipo;
        Mesa = tipo == TipoComanda.Mesa ? mesa : null;
        Cliente = Guarda.TextoOpcional(cliente, 40);
        Consumo = consumo;
    }

    public ItemComanda AdicionarItem(Produto produto, OpcoesDoItem opcoes, string lancadoPor, DateTime agora, bool peloCliente = false)
    {
        GarantirAberta();
        var item = new ItemComanda(produto, opcoes, lancadoPor, agora, peloCliente, Consumo);
        _itens.Add(item);
        return item;
    }

    /// <summary>Altera um item. Se ele já estava na cozinha e algo mudou, a cozinha precisa ser avisada.</summary>
    public AlteracaoDeItem EditarItem(int itemId, Produto produto, OpcoesDoItem opcoes)
    {
        GarantirAberta();
        var item = BuscarItem(itemId);
        if (item.Status == StatusItem.Cancelado) throw new RegraDeNegocioException(MensagensDeErro.ITEM_CANCELADO);
        if (item.Pago) throw new RegraDeNegocioException(MensagensDeErro.ITEM_JA_PAGO);

        var antes = item.Copiar();
        item.AplicarOpcoes(produto, opcoes, Consumo);
        return new AlteracaoDeItem(antes, item, item.Status == StatusItem.Enviado && item.DiferenteDe(antes));
    }

    /// <summary>Item não enviado some; item já na cozinha fica cancelado (e a cozinha é avisada).</summary>
    public RemocaoDeItem RemoverItem(int itemId, string por, DateTime agora)
    {
        GarantirAberta();
        var item = BuscarItem(itemId);
        if (item.Pago) throw new RegraDeNegocioException(MensagensDeErro.ITEM_JA_PAGO);
        switch (item.Status)
        {
            case StatusItem.Pendente:
                _itens.Remove(item);
                return new RemocaoDeItem(item, false);
            case StatusItem.Enviado:
                item.Cancelar(por, agora);
                return new RemocaoDeItem(item, true);
            default:
                throw new RegraDeNegocioException(MensagensDeErro.ITEM_CANCELADO);
        }
    }

    /// <summary>Marca os itens novos como enviados e devolve quais são, para imprimir.</summary>
    public IReadOnlyList<ItemComanda> EnviarPendentes(DateTime agora)
    {
        GarantirAberta();
        var pendentes = ItensPendentes.ToList();
        if (pendentes.Count == 0) throw new RegraDeNegocioException(MensagensDeErro.NADA_PARA_ENVIAR);
        pendentes.ForEach(i => i.MarcarEnviado(agora));
        return pendentes;
    }

    /// <summary>Lanches/porções enviados que ainda não ficaram prontos.</summary>
    public IEnumerable<ItemComanda> ItensNaCozinha => _itens.Where(i => i.NaCozinha);

    /// <summary>
    /// O pedido saiu da cozinha: marca como prontos os itens que estavam lá. Vale também para conta já fechada
    /// (cliente do balcão que pagou antes); devolve quantos itens foram marcados.
    /// </summary>
    public int MarcarPronto(DateTime agora)
    {
        if (Status == StatusComanda.Cancelada) throw new RegraDeNegocioException(MensagensDeErro.COMANDA_CANCELADA_SEM_COZINHA);
        var itens = ItensNaCozinha.ToList();
        if (itens.Count == 0) throw new RegraDeNegocioException(MensagensDeErro.NADA_NA_COZINHA);
        itens.ForEach(i => i.MarcarPronto(agora));
        return itens.Count;
    }

    /// <summary>
    /// Fecha a conta cobrando o que ainda está em aberto. Taxa e desconto informados valem para esse restante
    /// (os dos recebimentos parciais já foram cobrados).
    /// Com <paramref name="enviarPendentes"/> o cliente paga antes (ex.: balcão): os itens ainda não enviados
    /// vão para a cozinha junto com o fechamento (o cupom sai com PAGO). Devolve esses itens, para imprimir.
    /// </summary>
    public IReadOnlyList<ItemComanda> Fechar(decimal desconto, decimal taxaServico, IEnumerable<PagamentoInformado> pagamentos,
        string por, DateTime agora, bool enviarPendentes = false)
    {
        GarantirAberta();
        var pendentes = ItensPendentes.ToList();
        if (pendentes.Count > 0 && !enviarPendentes) throw new RegraDeNegocioException(MensagensDeErro.ITENS_NAO_ENVIADOS);
        var (desc, taxa) = ValidarAjustes(desconto, taxaServico);

        var resultado = CalculadoraFechamento.Calcular(SubtotalEmAberto + taxa - desc, pagamentos);
        if (!resultado.Ok) throw new RegraDeNegocioException(resultado.Erro!);

        pendentes.ForEach(i => i.MarcarEnviado(agora));
        Desconto += desc;
        TaxaServico += taxa;
        _pagamentos.AddRange(resultado.Pagamentos);
        Concluir(resultado.Troco, por, agora);
        return pendentes;
    }

    /// <summary>
    /// Recebe só os itens escolhidos (ex.: cada um paga o seu). A comanda segue aberta para o resto;
    /// se não sobrar nada em aberto, ela fecha sozinha.
    /// </summary>
    /// <param name="quantidades">Unidades a pagar de cada item (ex.: 1 dos 2 X-Bacon); item fora dele = todas as unidades.</param>
    public RecebimentoParcial ReceberItens(IEnumerable<int> itemIds, decimal desconto, decimal taxaServico,
        IEnumerable<PagamentoInformado> pagamentos, string por, DateTime agora, IReadOnlyDictionary<int, int>? quantidades = null)
    {
        GarantirAberta();
        var escolhidos = Escolher(itemIds, quantidades);
        foreach (var (i, _) in escolhidos)
        {
            if (i.Status == StatusItem.Cancelado) throw new RegraDeNegocioException(MensagensDeErro.ITEM_CANCELADO);
            if (i.Pago) throw new RegraDeNegocioException(MensagensDeErro.ITEM_JA_PAGO);
            if (i.Status == StatusItem.Pendente) throw new RegraDeNegocioException(MensagensDeErro.ITEM_SELECIONADO_NAO_ENVIADO);
        }
        var (desc, taxa) = ValidarAjustes(desconto, taxaServico);
        var subtotal = escolhidos.Sum(e => e.Item.PrecoUnitarioFinal * e.Unidades);

        var resultado = CalculadoraFechamento.Calcular(subtotal + taxa - desc, pagamentos);
        if (!resultado.Ok) throw new RegraDeNegocioException(resultado.Erro!);

        var parcial = new RecebimentoParcial(_parciais.Count + 1, subtotal, taxa, desc, resultado.Troco, por, agora);
        _parciais.Add(parcial);
        // Pagou só parte das unidades: separa numa linha própria, que fica paga; o resto segue em aberto.
        var itens = escolhidos.Select(e => e.Unidades == e.Item.Quantidade ? e.Item : Adicionar(e.Item.Separar(e.Unidades))).ToList();
        itens.ForEach(i => i.MarcarPago(parcial.Numero));
        foreach (var p in resultado.Pagamentos) p.MarcarParcial(parcial.Numero);
        _pagamentos.AddRange(resultado.Pagamentos);
        Desconto += desc;
        TaxaServico += taxa;

        if (!ItensEmAberto.Any()) Concluir(resultado.Troco, por, agora);
        return parcial;
    }

    /// <summary>
    /// Os itens em aberto como vão na conta impressa do Pix "por itens": com só parte das unidades, sai uma cópia
    /// com essa quantidade (nada muda na comanda). <paramref name="itemIds"/> nulo = tudo o que está em aberto.
    /// </summary>
    public IReadOnlyList<ItemComanda> ItensParaConta(IEnumerable<int>? itemIds, IReadOnlyDictionary<int, int>? quantidades = null) =>
        itemIds is null
            ? ItensEmAberto.OrderBy(i => i.Id).ToList()
            : Escolher(itemIds, quantidades).Where(e => ItensEmAberto.Contains(e.Item)).OrderBy(e => e.Item.Id)
                .Select(e => e.Unidades == e.Item.Quantidade ? e.Item : e.Item.CopiaCom(e.Unidades)).ToList();

    private List<(ItemComanda Item, int Unidades)> Escolher(IEnumerable<int> itemIds, IReadOnlyDictionary<int, int>? quantidades)
    {
        var escolhidos = itemIds.Distinct().Select(BuscarItem).Select(i =>
        {
            var unidades = quantidades != null && quantidades.TryGetValue(i.Id, out var n) ? n : i.Quantidade;
            if (unidades < 1 || unidades > i.Quantidade) throw new RegraDeNegocioException(MensagensDeErro.QUANTIDADE_A_PAGAR_INVALIDA);
            return (i, unidades);
        }).ToList();
        if (escolhidos.Count == 0) throw new RegraDeNegocioException(MensagensDeErro.NENHUM_ITEM_SELECIONADO);
        return escolhidos;
    }

    private ItemComanda Adicionar(ItemComanda item)
    {
        _itens.Add(item);
        return item;
    }

    private static (decimal Desconto, decimal Taxa) ValidarAjustes(decimal desconto, decimal taxaServico)
    {
        if (desconto < 0 || taxaServico < 0) throw new RegraDeNegocioException(MensagensDeErro.DESCONTO_OU_TAXA_NEGATIVOS);
        return (Math.Round(desconto, 2), Math.Round(taxaServico, 2));
    }

    private void Concluir(decimal troco, string por, DateTime agora)
    {
        Troco = troco;
        Status = StatusComanda.Fechada;
        FechadaEm = agora;
        FechadaPor = por;
    }

    /// <summary>Cancela a comanda inteira. Devolve os itens que estavam na cozinha, para avisá-la.</summary>
    public IReadOnlyList<ItemComanda> Cancelar(string? motivo, string por, DateTime agora)
    {
        GarantirAberta();
        if (_parciais.Count > 0) throw new RegraDeNegocioException(MensagensDeErro.COMANDA_COM_RECEBIMENTO_PARCIAL);
        var naCozinha = ItensEnviados.ToList();
        foreach (var i in ItensAtivos.ToList()) i.Cancelar(por, agora);
        Status = StatusComanda.Cancelada;
        CanceladaEm = agora;
        CanceladaPor = por;
        MotivoCancelamento = Guarda.TextoOpcional(motivo, 200);
        return naCozinha;
    }

    /// <summary>Aberta por engano e sem nada lançado: pode sumir sem deixar rastro no histórico.</summary>
    public bool Vazia => Status == StatusComanda.Aberta && _itens.Count == 0 && _pagamentos.Count == 0;

    /// <summary>Última vez que algo foi para a cozinha (para o painel mostrar há quanto tempo).</summary>
    public DateTime? UltimoEnvioEm => _itens.Where(i => i.Status == StatusItem.Enviado).Max(i => i.EnviadoEm);

    public void GarantirFechada()
    {
        if (Status != StatusComanda.Fechada) throw new RegraDeNegocioException(MensagensDeErro.COMANDA_NAO_FOI_FECHADA);
    }

    private void GarantirAberta()
    {
        if (Status != StatusComanda.Aberta) throw new RegraDeNegocioException(MensagensDeErro.COMANDA_NAO_ESTA_ABERTA);
    }

    private ItemComanda BuscarItem(int itemId) =>
        _itens.FirstOrDefault(i => i.Id == itemId) ?? throw new NotFoundException(MensagensDeErro.ITEM_NAO_ENCONTRADO);
}
