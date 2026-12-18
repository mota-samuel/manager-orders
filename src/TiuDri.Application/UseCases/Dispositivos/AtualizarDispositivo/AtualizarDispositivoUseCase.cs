namespace TiuDri.Application.UseCases.Dispositivos.AtualizarDispositivo;

public class AtualizarDispositivoUseCase(IDispositivoRepository repositorio, IPessoaRepository pessoas, IUnitOfWork unitOfWork,
    IUsuarioLogado usuario) : IAtualizarDispositivoUseCase
{
    public async Task Execute(int id, RequestAtualizarDispositivoJson request)
    {
        var dispositivo = await repositorio.PorId(id) ?? throw new NotFoundException(MensagensDeErro.APARELHO_NAO_ENCONTRADO);
        if (!request.Ativo && dispositivo.Id == usuario.Obter().Id)
            throw new RegraDeNegocioException(MensagensDeErro.NAO_PODE_BLOQUEAR_PROPRIO_APARELHO);

        var pessoaId = request.PessoaId is > 0 ? request.PessoaId : dispositivo.PessoaId;
        if (pessoaId is { } pid)
        {
            // Aparelho de uma pessoa: nome e nível vêm do cadastro dela.
            var pessoa = await pessoas.PorId(pid) ?? throw new NotFoundException(MensagensDeErro.PESSOA_NAO_ENCONTRADA);
            if (pid != dispositivo.PessoaId && pessoa.Nivel != NivelAcesso.Equipe && !usuario.GerenteNoCaixa)
                throw new AcessoNegadoException(MensagensDeErro.GERENTE_SO_NO_CAIXA);
            dispositivo.Vincular(pessoa);
            dispositivo.Ativar(request.Ativo && pessoa.Ativa);
        }
        else
        {
            new AtualizarDispositivoValidator().ValidarOuLancar(request);
            // Mudar o nível de acesso é decisão do computador do caixa: um aparelho gerente não promove outros.
            var nivel = request.Nivel.ParaDominio();
            if (nivel is { } n && n != dispositivo.Nivel && !usuario.GerenteNoCaixa)
                throw new AcessoNegadoException(MensagensDeErro.GERENTE_SO_NO_CAIXA);
            dispositivo.Atualizar(request.Nome!, request.Ativo, nivel);
        }
        await unitOfWork.Commit();
    }
}
