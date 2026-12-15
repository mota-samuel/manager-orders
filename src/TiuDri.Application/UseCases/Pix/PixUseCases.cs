using TiuDri.Domain.Services.Mesas;

namespace TiuDri.Application.UseCases.Pix;

public interface IObterPixUseCase { Task<ResponsePixConfigJson> Execute(); }
public interface IAtualizarPixUseCase { Task<ResponsePixConfigJson> Execute(RequestPixJson request); }
public interface IGerarCobrancaPixUseCase { Task<ResponsePixCobrancaJson> Execute(decimal valor, int? comandaId); }
public interface IImprimirCobrancaPixUseCase { Task<ResponsePixComImpressaoJson> Execute(int comandaId, RequestCobrancaPixJson request); }

public class ObterPixUseCase(IConfiguracaoRepository configuracoes) : IObterPixUseCase
{
    public async Task<ResponsePixConfigJson> Execute() => Resposta(await configuracoes.Obter());

    internal static ResponsePixConfigJson Resposta(Configuracao c) =>
        new(c.PixAtivo, c.PixTipo?.ParaComunicacao(), c.PixChave, c.PixChaveParaExibir, c.PixNome, c.PixCidade);
}

public class AtualizarPixUseCase(IConfiguracaoRepository configuracoes, IUnitOfWork unitOfWork) : IAtualizarPixUseCase
{
    public async Task<ResponsePixConfigJson> Execute(RequestPixJson request)
    {
        var c = await configuracoes.Obter();
        c.AtualizarPix(request.Tipo.ParaDominio(), request.Chave, request.Nome, request.Cidade);
        await unitOfWork.Commit();
        return ObterPixUseCase.Resposta(c);
    }
}

/// <summary>QR Code do Pix com o valor, para o cliente escanear na tela do caixa ou do celular.</summary>
public class GerarCobrancaPixUseCase(IConfiguracaoRepository configuracoes, IGeradorQrCode qr) : IGerarCobrancaPixUseCase
{
    public async Task<ResponsePixCobrancaJson> Execute(decimal valor, int? comandaId)
    {
        var c = await configuracoes.Obter();
        if (!c.PixAtivo) throw new RegraDeNegocioException(MensagensDeErro.PIX_NAO_CONFIGURADO);
        valor = Math.Round(valor, 2);
        var texto = c.PixCopiaECola(valor, comandaId is null ? null : $"COMANDA{comandaId}")
            ?? throw new RegraDeNegocioException(MensagensDeErro.VALOR_PIX_INVALIDO);
        return new(valor, texto, qr.Svg(texto), c.PixChaveParaExibir!, c.PixNome!);
    }
}

/// <summary>Pagamento com Pix no fechamento: imprime o QR com o valor e devolve o mesmo QR para a tela.</summary>
public class ImprimirCobrancaPixUseCase(IComandaRepository comandas, IGerarCobrancaPixUseCase gerar, IImpressorDeComanda impressor)
    : IImprimirCobrancaPixUseCase
{
    public async Task<ResponsePixComImpressaoJson> Execute(int comandaId, RequestCobrancaPixJson request)
    {
        var comanda = await comandas.PorId(comandaId) ?? throw new NotFoundException(MensagensDeErro.COMANDA_NAO_ENCONTRADA);
        if (comanda.Status != StatusComanda.Aberta) throw new RegraDeNegocioException(MensagensDeErro.COMANDA_NAO_ESTA_ABERTA);
        var cobranca = await gerar.Execute(request.Valor, comandaId);   // valida Pix configurado e valor
        // A conta inteira (o que está em aberto) ou só os itens marcados no "por itens".
        var itens = comanda.ItensEmAberto.Where(i => request.ItemIds is null || request.ItemIds.Contains(i.Id)).OrderBy(i => i.Id).ToList();
        return new(cobranca, await impressor.CobrancaPix(comanda, cobranca.Valor, itens,
            Math.Max(0, request.TaxaServico), Math.Max(0, request.Desconto)));
    }
}
