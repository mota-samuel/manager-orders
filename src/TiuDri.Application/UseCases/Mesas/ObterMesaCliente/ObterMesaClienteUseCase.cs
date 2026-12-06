using TiuDri.Application.UseCases.Cardapio.ObterCardapio;

namespace TiuDri.Application.UseCases.Mesas.ObterMesaCliente;

public class ObterMesaClienteUseCase(IConfiguracaoRepository configuracoes, IComandaRepository comandas,
    IChamadoRepository chamados, IObterCardapioUseCase cardapio) : IObterMesaClienteUseCase
{
    public async Task<ResponseMesaClienteJson> Execute(int mesa, string token)
    {
        var cfg = await MesaDoQr.Validar(configuracoes, mesa, token);
        var comanda = await comandas.AbertaDaMesa(mesa);
        var abertos = (await chamados.Pendentes()).Where(c => c.Mesa == mesa).Select(c => c.Tipo.ParaComunicacao()).Distinct().ToList();
        return new(cfg.NomeLoja, cfg.Slogan, mesa, await cardapio.Execute(), comanda.ParaContaDoCliente(), abertos);
    }
}
