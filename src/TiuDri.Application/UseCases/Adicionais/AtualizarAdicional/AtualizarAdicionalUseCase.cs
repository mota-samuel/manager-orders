using TiuDri.Application.UseCases.Adicionais.CriarAdicional;

namespace TiuDri.Application.UseCases.Adicionais.AtualizarAdicional;

public class AtualizarAdicionalUseCase(IAdicionalRepository repositorio, IUnitOfWork unitOfWork, INotificador notificador) : IAtualizarAdicionalUseCase
{
    public async Task Execute(int id, RequestAdicionalJson request)
    {
        new AdicionalValidator().ValidarOuLancar(request);
        var entidade = await repositorio.PorId(id) ?? throw new NotFoundException(MensagensDeErro.ADICIONAL_NAO_ENCONTRADO);
        entidade.Atualizar(request.Nome!, request.Preco, request.Ativo);
        await unitOfWork.Commit();
        notificador.Publicar(Eventos.Cardapio);
    }
}
