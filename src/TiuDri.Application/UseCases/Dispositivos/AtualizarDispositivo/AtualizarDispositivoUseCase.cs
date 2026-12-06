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

        // Dar acesso de gerente é decisão do caixa: um aparelho gerente não promove outros.
        if (request.Gerente is { } g && g != dispositivo.Gerente && !usuario.Local)
            throw new AcessoNegadoException(MensagensDeErro.GERENTE_SO_NO_CAIXA);

        dispositivo.Atualizar(request.Nome!, request.Ativo, request.Gerente);
        await unitOfWork.Commit();
    }
}
