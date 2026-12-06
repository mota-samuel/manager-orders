namespace TiuDri.Application.UseCases.Configuracoes.AtualizarConfiguracao;

public class AtualizarConfiguracaoUseCase(
    IConfiguracaoRepository configuracoes, IComandaRepository comandas, IUnitOfWork unitOfWork, INotificador notificador)
    : IAtualizarConfiguracaoUseCase
{
    public async Task<ResponseConfiguracaoJson> Execute(RequestConfiguracaoJson request)
    {
        new ConfiguracaoValidator().ValidarOuLancar(request);
        var c = await configuracoes.Obter();
        c.Atualizar(request.NomeLoja!, request.QuantidadeMesas, request.TaxaServicoPercentual, request.MensagemRodape,
            await comandas.MaiorMesaEmUso(), request.Slogan);
        await unitOfWork.Commit();
        notificador.Publicar(Eventos.Comandas);
        return new(c.NomeLoja, c.QuantidadeMesas, c.TaxaServicoPercentual, c.MensagemRodape, c.Slogan);
    }
}
