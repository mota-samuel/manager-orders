namespace TiuDri.Application.UseCases.Comandas.FecharComanda;

/// <summary>Fecha a conta com pagamento misto, calcula o troco e imprime o comprovante (e o pedido, se pagou antes).</summary>
public class FecharComandaUseCase(
    IComandaRepository comandas, IUnitOfWork unitOfWork, IUsuarioLogado usuario, IRelogio relogio,
    IImpressorDeComanda impressor, INotificador notificador) : IFecharComandaUseCase
{
    public async Task<ResponseComandaComImpressaoJson> Execute(int comandaId, RequestFecharComandaJson request)
    {
        new FecharComandaValidator().ValidarOuLancar(request);
        var comanda = await comandas.PorId(comandaId) ?? throw new NotFoundException(MensagensDeErro.COMANDA_NAO_ENCONTRADA);

        var pagamentos = (request.Pagamentos ?? []).Select(p => new PagamentoInformado(p.Forma.ParaDominio(), p.Valor));
        var enviados = comanda.Fechar(request.Desconto, request.TaxaServico, pagamentos, usuario.Obter().Nome, relogio.Agora,
            request.EnviarPendentes);
        await unitOfWork.Commit();
        notificador.Publicar(Eventos.Comandas);

        // Pagou antes de ir para a cozinha: o pedido sai agora, já com PAGO (a comanda está fechada).
        var cozinha = enviados.Count > 0 ? await impressor.Pedido(comanda, enviados) : null;
        return new(comanda.ParaResposta(), request.Imprimir ? await impressor.Comprovante(comanda) : null, cozinha);
    }
}
