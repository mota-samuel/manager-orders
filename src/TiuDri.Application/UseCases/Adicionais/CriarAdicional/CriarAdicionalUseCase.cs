namespace TiuDri.Application.UseCases.Adicionais.CriarAdicional;

public class CriarAdicionalUseCase(IAdicionalRepository repositorio, IUnitOfWork unitOfWork, INotificador notificador) : ICriarAdicionalUseCase
{
    public async Task<ResponseIdJson> Execute(RequestAdicionalJson request)
    {
        new AdicionalValidator().ValidarOuLancar(request);
        var entidade = new Adicional(request.Nome!, request.Preco, request.Ativo);
        await repositorio.Adicionar(entidade);
        await unitOfWork.Commit();
        notificador.Publicar(Eventos.Cardapio);
        return new ResponseIdJson(entidade.Id);
    }
}
