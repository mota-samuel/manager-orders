namespace TiuDri.Application.UseCases.Mesas;

internal static class MesaDoQr
{
    /// <summary>Confere o código da mesa no QR (e se o pedido pelo celular está ligado).</summary>
    public static async Task<Configuracao> Validar(IConfiguracaoRepository configuracoes, int mesa, string token)
    {
        var cfg = await configuracoes.Obter();
        if (!cfg.MesaValida(mesa, token)) throw new NotFoundException(MensagensDeErro.MESA_QR_INVALIDA);
        return cfg;
    }
}
