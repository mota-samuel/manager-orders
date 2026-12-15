namespace TiuDri.Application.UseCases.Dispositivos.ObterDispositivoAtual;

public class ObterDispositivoAtualUseCase(IUsuarioLogado usuario) : IObterDispositivoAtualUseCase
{
    public ResponseDispositivoJson Execute()
    {
        var d = usuario.Obter();
        return new(d.Id, d.Nome, usuario.Gerente, usuario.Local, usuario.Caixa, d.PessoaId);
    }
}
