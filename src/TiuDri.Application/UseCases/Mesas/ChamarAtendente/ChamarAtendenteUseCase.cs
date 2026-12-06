namespace TiuDri.Application.UseCases.Mesas.ChamarAtendente;

/// <summary>"Chamar garçom" / "Pedir a conta". Tocar de novo não duplica o chamado.</summary>
public class ChamarAtendenteUseCase(IConfiguracaoRepository configuracoes, IChamadoRepository chamados,
    IUnitOfWork unitOfWork, IRelogio relogio, INotificador notificador) : IChamarAtendenteUseCase
{
    public async Task Execute(int mesa, string token, RequestChamarJson request)
    {
        await MesaDoQr.Validar(configuracoes, mesa, token);
        if (!Enum.IsDefined(request.Tipo)) throw new ErrorOnValidationException([MensagensDeErro.TIPO_CHAMADO_INVALIDO]);
        var tipo = request.Tipo.ParaDominio();
        if (await chamados.PendenteDa(mesa, tipo) is null)
        {
            await chamados.Adicionar(new Chamado(mesa, tipo, relogio.Agora));
            await unitOfWork.Commit();
        }
        notificador.Publicar(Eventos.Chamados);
    }
}
