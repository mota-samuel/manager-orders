namespace TiuDri.Application.UseCases.Comandas.ObterComanda;

public class ObterComandaUseCase(IComandaRepository comandas) : IObterComandaUseCase
{
    public async Task<ResponseComandaJson> Execute(int id) =>
        (await comandas.PorId(id) ?? throw new NotFoundException(MensagensDeErro.COMANDA_NAO_ENCONTRADA)).ParaResposta();
}
