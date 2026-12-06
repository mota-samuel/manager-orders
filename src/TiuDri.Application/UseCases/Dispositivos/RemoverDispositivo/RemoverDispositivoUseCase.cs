namespace TiuDri.Application.UseCases.Dispositivos.RemoverDispositivo;

public class RemoverDispositivoUseCase(IDispositivoRepository repositorio, IUnitOfWork unitOfWork, IUsuarioLogado usuario)
    : IRemoverDispositivoUseCase
{
    public async Task Execute(int id)
    {
        if (id == usuario.Obter().Id) throw new RegraDeNegocioException(MensagensDeErro.NAO_PODE_REMOVER_PROPRIO_APARELHO);
        var dispositivo = await repositorio.PorId(id) ?? throw new NotFoundException(MensagensDeErro.APARELHO_NAO_ENCONTRADO);
        repositorio.Remover(dispositivo);
        await unitOfWork.Commit();
    }
}
