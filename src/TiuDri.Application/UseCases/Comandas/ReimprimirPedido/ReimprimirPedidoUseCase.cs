namespace TiuDri.Application.UseCases.Comandas.ReimprimirPedido;

public class ReimprimirPedidoUseCase(IComandaRepository comandas, IImpressorDeComanda impressor) : IReimprimirPedidoUseCase
{
    public async Task<ResponseSoImpressaoJson> Execute(int comandaId)
    {
        var comanda = await comandas.PorId(comandaId) ?? throw new NotFoundException(MensagensDeErro.COMANDA_NAO_ENCONTRADA);
        var enviados = comanda.ItensEnviados.ToList();
        if (enviados.Count == 0) throw new RegraDeNegocioException(MensagensDeErro.NADA_ENVIADO);
        return new(await impressor.Pedido(comanda, enviados, reimpressao: true));
    }
}
