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

        // Modelo estatístico com o histórico (60 dias); sem pedidos suficientes, fica a média simples.
        var itens = await comandas.LanchesEnviadosDesde(agora - ModeloDeTempo.Historico);
        var modelo = ModeloDeTempo.Ajustar(ModeloDeTempo.MontarHistorico(itens), agora);
        var envios = ModeloDeTempo.Envios(itens);
        DateTime? PrevistoEm(PedidoNaFila p)
        {
            if (modelo is null) return null;
            var k = envios.FindIndex(x => x.ComandaId == p.ComandaId && x.EnviadoEm == p.EnviadoEm);
            return p.EnviadoEm.AddMinutes(modelo.Prever(p.Lanches, k < 0 ? 0 : ModeloDeTempo.FilaNoEnvio(envios, k)));
        }

        return new(e.MinutosPorLanche, e.PisoMinutos, e.PedidosConsiderados, e.SoDoDia, e.LanchesNaFila,
            modelo?.Prever(1, e.LanchesNaFila) ?? e.PrevisaoMinutos(1),
            e.Fila.Select(p => new ResponsePedidoNaFilaJson(p.ComandaId, p.Identificacao, p.ContaFechada, p.EnviadoEm, p.Lanches, PrevistoEm(p))).ToList(),
            modelo is null ? null : new ResponseModeloTempoJson(modelo.TempoFixo, modelo.PorLanche, modelo.PorLancheNaFila, modelo.Margem80, modelo.Pedidos),
            modelo?.Ate(1, e.LanchesNaFila));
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
