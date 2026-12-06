namespace TiuDri.Application.UseCases.Dispositivos.AtualizarDispositivo;

public class AtualizarDispositivoUseCase(IDispositivoRepository repositorio, IUnitOfWork unitOfWork, IUsuarioLogado usuario)
    : IAtualizarDispositivoUseCase
{
    public async Task Execute(int id, RequestAtualizarDispositivoJson request)
    {
        new AtualizarDispositivoValidator().ValidarOuLancar(request);
        var dispositivo = await repositorio.PorId(id) ?? throw new NotFoundException(MensagensDeErro.APARELHO_NAO_ENCONTRADO);
        if (!request.Ativo && dispositivo.Id == usuario.Obter().Id)
            throw new RegraDeNegocioException(MensagensDeErro.NAO_PODE_BLOQUEAR_PROPRIO_APARELHO);

        dispositivo.Atualizar(request.Nome!, request.Ativo);
        await unitOfWork.Commit();
    }
}
