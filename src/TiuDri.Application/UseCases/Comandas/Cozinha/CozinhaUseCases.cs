using TiuDri.Application.Mapeamento;
using TiuDri.Communication.Responses;
using TiuDri.Domain.Repositories;
using TiuDri.Domain.Services.Cozinha;
using TiuDri.Domain.Services.Notificacao;
using TiuDri.Domain.Services.Relogio;
using TiuDri.Exception;
using TiuDri.Exception.ExceptionBase;

namespace TiuDri.Application.UseCases.Comandas.Cozinha;

public interface IObterTempoDeCozinhaUseCase
{
    Task<ResponseCozinhaJson> Execute();
}

/// <summary>Tempo médio por lanche, fila da cozinha e previsão (ver <see cref="TempoDeCozinha"/>).</summary>
public class ObterTempoDeCozinhaUseCase(IComandaRepository comandas, IRelogio relogio) : IObterTempoDeCozinhaUseCase
{
    public async Task<ResponseCozinhaJson> Execute()
    {
        var agora = relogio.Agora;
        // Pedido pronto agora pode ter sido enviado até 2 h antes do começo da janela.
        var e = TempoDeCozinha.Calcular(await comandas.ComEnviosDesde(TempoDeCozinha.Desde(agora) - TempoDeCozinha.MaiorTempoValido), agora);
        return new(e.MinutosPorLanche, e.PisoMinutos, e.PedidosConsiderados, e.SoDoDia, e.LanchesNaFila, e.PrevisaoMinutos(1),
            e.Fila.Select(p => new ResponsePedidoNaFilaJson(p.ComandaId, p.Identificacao, p.ContaFechada, p.EnviadoEm, p.Lanches)).ToList());
    }
}

public interface IMarcarProntoUseCase
{
    Task<ResponseComandaJson> Execute(int comandaId);
}

/// <summary>O pedido saiu da cozinha: marca como pronto (inclusive de conta já fechada, como o balcão que pagou antes).</summary>
public class MarcarProntoUseCase(IComandaRepository comandas, IUnitOfWork unitOfWork, IRelogio relogio, INotificador notificador)
    : IMarcarProntoUseCase
{
    public async Task<ResponseComandaJson> Execute(int comandaId)
    {
        var comanda = await comandas.PorId(comandaId) ?? throw new NotFoundException(MensagensDeErro.COMANDA_NAO_ENCONTRADA);
        comanda.MarcarPronto(relogio.Agora);
        await unitOfWork.Commit();
        notificador.Publicar(Eventos.Comandas);
        return comanda.ParaResposta();
    }
}
