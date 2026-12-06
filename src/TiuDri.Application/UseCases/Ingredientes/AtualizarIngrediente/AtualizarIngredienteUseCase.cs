using TiuDri.Application.UseCases.Ingredientes.CriarIngrediente;

namespace TiuDri.Application.UseCases.Ingredientes.AtualizarIngrediente;

public class AtualizarIngredienteUseCase(IIngredienteRepository repositorio, IUnitOfWork unitOfWork, INotificador notificador) : IAtualizarIngredienteUseCase
{
    public async Task Execute(int id, RequestIngredienteJson request)
    {
        new IngredienteValidator().ValidarOuLancar(request);
        var entidade = await repositorio.PorId(id) ?? throw new NotFoundException(MensagensDeErro.INGREDIENTE_NAO_ENCONTRADO);
        entidade.Atualizar(request.Nome!, request.ValorTroca, request.DescontoAoTirar);
        await unitOfWork.Commit();
        notificador.Publicar(Eventos.Cardapio);
    }
}
