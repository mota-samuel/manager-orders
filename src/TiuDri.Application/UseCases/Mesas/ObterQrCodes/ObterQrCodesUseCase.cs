using TiuDri.Domain.Services.Mesas;

namespace TiuDri.Application.UseCases.Mesas.ObterQrCodes;

/// <summary>Cartões das mesas. Com <c>novos</c>, troca a chave: os cartões antigos param de funcionar.</summary>
public class ObterQrCodesUseCase(IConfiguracaoRepository configuracoes, IUnitOfWork unitOfWork,
    IEnderecosDaRede rede, IGeradorQrCode qr) : IObterQrCodesUseCase
{
    public async Task<ResponseQrCodesJson> Execute(string enderecoDaRequisicao, bool novos = false)
    {
        var c = await configuracoes.Obter();
        if (novos) c.GerarNovosQrCodes();
        else c.GarantirChaveQrCode();
        await unitOfWork.Commit();

        var endereco = EnderecoDoCardapio.Resolver(c, rede, enderecoDaRequisicao);
        var wifi = EnderecoDoCardapio.QrWifi(c);
        var mesas = Enumerable.Range(1, c.QuantidadeMesas).Select(m =>
        {
            var url = EnderecoDoCardapio.LinkDaMesa(endereco, c, m);
            return new ResponseQrCodeMesaJson(m, url, qr.Svg(url));
        }).ToList();
        return new(c.PedidoPeloCelular, endereco, c.NomeLoja, c.Slogan, c.WifiNome, c.WifiSenha, wifi is null ? null : qr.Svg(wifi), mesas);
    }
}
