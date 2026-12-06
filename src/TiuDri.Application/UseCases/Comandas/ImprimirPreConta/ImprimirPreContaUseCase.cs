namespace TiuDri.Application.UseCases.Comandas.ImprimirPreConta;

public class ImprimirPreContaUseCase(IComandaRepository comandas, IImpressorDeComanda impressor) : IImprimirPreContaUseCase
{
    public async Task<ResponseSoImpressaoJson> Execute(int comandaId, int? pessoas = null)
    {
        if (pessoas is < 1 or > Divisao.MaximoPessoas) throw new ErrorOnValidationException([MensagensDeErro.PESSOAS_INVALIDAS]);
        var comanda = await comandas.PorId(comandaId) ?? throw new NotFoundException(MensagensDeErro.COMANDA_NAO_ENCONTRADA);
        return new(await impressor.PreConta(comanda, pessoas));
    }
}
