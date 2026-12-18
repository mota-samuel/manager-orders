namespace TiuDri.Application.UseCases.Comandas.ObterPainel;

/// <summary>Visão geral: mesas e pedidos de balcão em aberto, e os chamados das mesas (QR Code).</summary>
public class ObterPainelUseCase(IComandaRepository comandas, IConfiguracaoRepository configuracoes, IChamadoRepository chamados,
    TiuDri.Application.UseCases.Comandas.Cozinha.IObterTempoDeCozinhaUseCase cozinha)
    : IObterPainelUseCase
{
    public async Task<ResponsePainelJson> Execute()
    {
        var cfg = await configuracoes.Obter();
        var abertas = await comandas.Abertas();
        var pendentes = await chamados.Pendentes();
        return new ResponsePainelJson(cfg.QuantidadeMesas, cfg.TaxaServicoPercentual,
            abertas.OrderBy(c => c.AbertaEm).Select(c => c.ParaResumo()).ToList(),
            pendentes.Select(c => c.ParaResposta()).ToList(), cfg.PedidoPeloCelular, cfg.PixAtivo, await cozinha.Execute());
    }
}
