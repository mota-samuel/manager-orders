namespace TiuDri.Application.UseCases.Ingredientes.CriarIngrediente;

public class CriarIngredienteUseCase(IIngredienteRepository repositorio, IUnitOfWork unitOfWork, INotificador notificador) : ICriarIngredienteUseCase
{
    public async Task<ResponseIdJson> Execute(RequestIngredienteJson request)
    {
        new IngredienteValidator().ValidarOuLancar(request);
        var entidade = new Ingrediente(request.Nome!, request.ValorTroca, request.DescontoAoTirar);
        await repositorio.Adicionar(entidade);
        await unitOfWork.Commit();
        notificador.Publicar(Eventos.Cardapio);
        return new ResponseIdJson(entidade.Id);
    }
}
