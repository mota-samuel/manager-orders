namespace TiuDri.Application.UseCases.Comandas.FecharComanda;

/// <summary>Fecha a conta com pagamento misto, calcula o troco e imprime o comprovante.</summary>
public class FecharComandaUseCase(
    IComandaRepository comandas, IUnitOfWork unitOfWork, IUsuarioLogado usuario, IRelogio relogio,
    IImpressorDeComanda impressor, INotificador notificador) : IFecharComandaUseCase
{
    public async Task<ResponseComandaComImpressaoJson> Execute(int comandaId, RequestFecharComandaJson request)
    {
        new FecharComandaValidator().ValidarOuLancar(request);
        var comanda = await comandas.PorId(comandaId) ?? throw new NotFoundException(MensagensDeErro.COMANDA_NAO_ENCONTRADA);

        var pagamentos = (request.Pagamentos ?? []).Select(p => new PagamentoInformado(p.Forma.ParaDominio(), p.Valor));
        comanda.Fechar(request.Desconto, request.TaxaServico, pagamentos, usuario.Obter().Nome, relogio.Agora);
        await unitOfWork.Commit();
        notificador.Publicar(Eventos.Comandas);

        return new(comanda.ParaResposta(), request.Imprimir ? await impressor.Comprovante(comanda) : null);
    }
}
