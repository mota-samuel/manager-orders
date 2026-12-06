using TiuDri.Application.UseCases.Categorias.CriarCategoria;

namespace TiuDri.Application.UseCases.Categorias.AtualizarCategoria;

public class AtualizarCategoriaUseCase(ICategoriaRepository repositorio, IUnitOfWork unitOfWork, INotificador notificador) : IAtualizarCategoriaUseCase
{
    public async Task Execute(int id, RequestCategoriaJson request)
    {
        new CategoriaValidator().ValidarOuLancar(request);
        var entidade = await repositorio.PorId(id) ?? throw new NotFoundException(MensagensDeErro.CATEGORIA_NAO_ENCONTRADA);
        entidade.Atualizar(request.Nome!, request.Ordem, request.Ativo, request.Bebida);
        await unitOfWork.Commit();
        notificador.Publicar(Eventos.Cardapio);
    }
}
