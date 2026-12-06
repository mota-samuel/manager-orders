namespace TiuDri.Application.UseCases.Comandas.DescartarComanda;

/// <summary>
/// Apaga comanda aberta sem nenhum item (garçom tocou na mesa e desistiu), para a mesa não ficar
/// "ocupada com R$ 0,00". Comanda com qualquer item precisa ser cancelada, para ficar no histórico.
/// </summary>
public class DescartarComandaUseCase(IComandaRepository comandas, IUnitOfWork unitOfWork, INotificador notificador)
    : IDescartarComandaUseCase
{
    public async Task Execute(int id)
    {
        var comanda = await comandas.PorId(id) ?? throw new NotFoundException(MensagensDeErro.COMANDA_NAO_ENCONTRADA);
        if (!comanda.Vazia) throw new RegraDeNegocioException(MensagensDeErro.COMANDA_NAO_VAZIA);
        comandas.Remover(comanda);
        await unitOfWork.Commit();
        notificador.Publicar(Eventos.Comandas);
    }
}
