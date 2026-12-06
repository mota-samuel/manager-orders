using TiuDri.Domain.Services.Mesas;

namespace TiuDri.Application.UseCases.Mesas.ObterPedidoCelular;

public class ObterPedidoCelularUseCase(IConfiguracaoRepository configuracoes, IEnderecosDaRede rede) : IObterPedidoCelularUseCase
{
    public async Task<ResponsePedidoCelularJson> Execute(string enderecoDaRequisicao) =>
        Resposta(await configuracoes.Obter(), rede, enderecoDaRequisicao);

    internal static ResponsePedidoCelularJson Resposta(Configuracao c, IEnderecosDaRede rede, string enderecoDaRequisicao) => new(
        c.PedidoPeloCelular, c.CodigoEquipe, c.WifiNome, c.WifiSenha, c.EnderecoCardapio,
        EnderecoDoCardapio.Resolver(c, rede, enderecoDaRequisicao), EnderecoDoCardapio.Sugeridos(rede, enderecoDaRequisicao));
}
