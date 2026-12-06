using TiuDri.Application.UseCases.Mesas.ObterPedidoCelular;
using TiuDri.Domain.Services.Mesas;

namespace TiuDri.Application.UseCases.Mesas.AtualizarPedidoCelular;

public class AtualizarPedidoCelularUseCase(IConfiguracaoRepository configuracoes, IUnitOfWork unitOfWork,
    IEnderecosDaRede rede, INotificador notificador) : IAtualizarPedidoCelularUseCase
{
    public async Task<ResponsePedidoCelularJson> Execute(RequestPedidoCelularJson request, string enderecoDaRequisicao)
    {
        var c = await configuracoes.Obter();
        c.AtualizarPedidoPeloCelular(request.Ativo, request.CodigoEquipe, request.WifiNome, request.WifiSenha, request.EnderecoCardapio);
        await unitOfWork.Commit();
        notificador.Publicar(Eventos.Comandas);
        return ObterPedidoCelularUseCase.Resposta(c, rede, enderecoDaRequisicao);
    }
}
