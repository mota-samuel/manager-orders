using TiuDri.Application.UseCases.Mesas;
using TiuDri.Domain.Services.Mesas;
using TiuDri.Domain.Services.Rede;

namespace TiuDri.Application.UseCases.Configuracoes.ObterAcessoRede;

public class ObterAcessoRedeUseCase(INomeNaRede nome, IEnderecosDaRede rede) : IObterAcessoRedeUseCase
{
    public ResponseAcessoRedeJson Execute() => new(
        nome.Nome.Length > 0 ? EnderecoDoCardapio.ComPorta($"http://{nome.Nome}", nome.Porta) : null,
        nome.Respondendo,
        nome.Problema,
        rede.Ipv4Locais().Select(ip => EnderecoDoCardapio.ComPorta($"http://{ip}", nome.Porta)).ToList());
}
