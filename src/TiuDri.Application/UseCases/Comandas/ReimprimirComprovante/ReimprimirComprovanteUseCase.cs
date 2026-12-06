namespace TiuDri.Application.UseCases.Comandas.ReimprimirComprovante;

public class ReimprimirComprovanteUseCase(IComandaRepository comandas, IImpressorDeComanda impressor) : IReimprimirComprovanteUseCase
{
    public async Task<ResponseSoImpressaoJson> Execute(int comandaId)
    {
        var comanda = await comandas.PorId(comandaId) ?? throw new NotFoundException(MensagensDeErro.COMANDA_NAO_ENCONTRADA);
        comanda.GarantirFechada();
        return new(await impressor.Comprovante(comanda, reimpressao: true));
    }
}
