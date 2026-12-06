namespace TiuDri.Application.UseCases.Comandas.ObterPainel;

/// <summary>Visão geral: mesas e pedidos de balcão em aberto.</summary>
public class ObterPainelUseCase(IComandaRepository comandas, IConfiguracaoRepository configuracoes) : IObterPainelUseCase
{
    public async Task<ResponsePainelJson> Execute()
    {
        var cfg = await configuracoes.Obter();
        var abertas = await comandas.Abertas();
        return new ResponsePainelJson(cfg.QuantidadeMesas, cfg.TaxaServicoPercentual,
            abertas.OrderBy(c => c.AbertaEm).Select(c => c.ParaResumo()).ToList());
    }
}
