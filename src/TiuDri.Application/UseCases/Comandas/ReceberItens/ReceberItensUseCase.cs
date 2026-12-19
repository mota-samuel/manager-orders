namespace TiuDri.Application.UseCases.Comandas.ReceberItens;

/// <summary>Recebe só os itens escolhidos ("cada um paga o seu") e imprime o comprovante parcial.</summary>
public class ReceberItensUseCase(
    IComandaRepository comandas, IUnitOfWork unitOfWork, IUsuarioLogado usuario, IRelogio relogio,
    IImpressorDeComanda impressor, INotificador notificador) : IReceberItensUseCase
{
    public async Task<ResponseRecebimentoComImpressaoJson> Execute(int comandaId, RequestReceberItensJson request)
    {
        new ReceberItensValidator().ValidarOuLancar(request);
        var comanda = await comandas.PorId(comandaId) ?? throw new NotFoundException(MensagensDeErro.COMANDA_NAO_ENCONTRADA);

        var pagamentos = (request.Pagamentos ?? []).Select(p => new PagamentoInformado(p.Forma.ParaDominio(), p.Valor));
        var parcial = comanda.ReceberItens(request.ItemIds!, request.Desconto, request.TaxaServico, pagamentos,
            usuario.Obter().Nome, relogio.Agora, request.Quantidades);
        await unitOfWork.Commit();
        notificador.Publicar(Eventos.Comandas);

        return new(comanda.ParaResposta(), parcial.ParaResposta(),
            request.Imprimir ? await impressor.ComprovanteParcial(comanda, parcial) : null);
    }
}
