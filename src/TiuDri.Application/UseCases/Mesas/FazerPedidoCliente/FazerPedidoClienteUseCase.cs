namespace TiuDri.Application.UseCases.Mesas.FazerPedidoCliente;

/// <summary>
/// Pedido do cliente pelo QR Code: entra na comanda da mesa (abre uma se não houver) como item
/// "não enviado". O atendente confere no painel e envia para a cozinha.
/// </summary>
public class FazerPedidoClienteUseCase(
    IConfiguracaoRepository configuracoes, IComandaRepository comandas, IProdutoRepository produtos,
    IUnitOfWork unitOfWork, IRelogio relogio, INotificador notificador) : IFazerPedidoClienteUseCase
{
    /// <summary>Trava contra brincadeira: muitos itens esperando conferência na mesma mesa.</summary>
    public const int MaximoAguardando = 40;

    public async Task<ResponseContaClienteJson> Execute(int mesa, string token, RequestPedidoClienteJson request)
    {
        await MesaDoQr.Validar(configuracoes, mesa, token);
        new FazerPedidoClienteValidator().ValidarOuLancar(request);

        var nome = string.IsNullOrWhiteSpace(request.Nome) ? null : request.Nome.Trim();
        var comanda = await comandas.AbertaDaMesa(mesa);
        if (comanda is null)
        {
            comanda = Comanda.Abrir(TipoComanda.Mesa, mesa, nome, "Cliente (celular)", relogio.Agora);
            await comandas.Adicionar(comanda);
        }
        var aguardando = comanda.ItensDoClienteAConferir.Sum(i => i.Quantidade);
        if (aguardando + request.Itens!.Sum(i => i.Quantidade) > MaximoAguardando)
            throw new RegraDeNegocioException(MensagensDeErro.MUITOS_PEDIDOS_AGUARDANDO);

        var lancadoPor = nome is null ? "Cliente (celular)" : $"{nome} (celular)";
        foreach (var i in request.Itens!)
        {
            var produto = await produtos.PorId(i.ProdutoId) ?? throw new NotFoundException(MensagensDeErro.PRODUTO_NAO_ENCONTRADO);
            // O cliente não mexe em preço: troca de ingrediente fica para o atendente ajustar.
            var opcoes = new OpcoesDoItem(i.Quantidade, i.Observacao, i.SemIngredienteIds, i.AdicionalIds, null, i.EntregarAgora, i.Consumo.ParaDominio());
            comanda.AdicionarItem(produto, opcoes, lancadoPor, relogio.Agora, peloCliente: true);
        }
        await unitOfWork.Commit();
        notificador.Publicar(Eventos.Comandas);
        notificador.Publicar(Eventos.Chamados);
        return comanda.ParaContaDoCliente();
    }
}
