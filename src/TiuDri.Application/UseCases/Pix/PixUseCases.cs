using TiuDri.Domain.Services.Mesas;

namespace TiuDri.Application.UseCases.Pix;

public interface IObterPixUseCase { Task<ResponsePixConfigJson> Execute(); }
public interface IAtualizarPixUseCase { Task<ResponsePixConfigJson> Execute(RequestPixJson request); }
public interface IGerarCobrancaPixUseCase { Task<ResponsePixCobrancaJson> Execute(decimal valor, int? comandaId); }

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
