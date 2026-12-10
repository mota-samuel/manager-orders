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

        // Mudar o nível de acesso é decisão do computador do caixa: um aparelho gerente não promove outros.
        var nivel = request.Nivel.ParaDominio();
        if (nivel is { } n && n != dispositivo.Nivel && !usuario.Local)
            throw new AcessoNegadoException(MensagensDeErro.GERENTE_SO_NO_CAIXA);

        dispositivo.Atualizar(request.Nome!, request.Ativo, nivel);
        await unitOfWork.Commit();
    }
}
