using System.Collections.Concurrent;
using Microsoft.Extensions.Logging;
using StatusImpressao = TiuDri.Communication.Enums.StatusImpressao;
using TiuDri.Communication.Responses;
using TiuDri.Domain.Comum;
using TiuDri.Domain.Entities;
using TiuDri.Domain.Enums;
using TiuDri.Domain.Impressao;
using TiuDri.Domain.Repositories;
using TiuDri.Domain.Services.Impressao;

namespace TiuDri.Application.Impressao;

/// <summary>
/// Decide para qual impressora vai cada documento e delega a impressão ao driver do tipo dela.
/// Falha de impressão não desfaz o pedido: o resultado volta para a tela avisar e permitir reimprimir.
/// </summary>
public class ServicoImpressao(
    IDestinoImpressaoRepository destinos,
    IEnumerable<IDriverImpressora> drivers,
    ILogger<ServicoImpressao> log) : IServicoImpressao
{
    // Evita que dois cupons sejam enviados ao mesmo tempo para a mesma impressora.
    private static readonly ConcurrentDictionary<int, SemaphoreSlim> Travas = new();

    public async Task<int> ColunasPara(TipoDocumento tipo) => (await destinos.PorTipo(tipo))?.Impressora?.Colunas ?? 48;

    public async Task<int?> ImpressoraPara(TipoDocumento tipo) => (await destinos.PorTipo(tipo))?.Impressora?.Id;

    public async Task<ResponseImpressaoJson> Imprimir(TipoDocumento tipo, Cupom cupom)
    {
        var destino = await destinos.PorTipo(tipo);
        if (destino?.Impressora is not { } impressora)
            return new(StatusImpressao.SemImpressora, $"Nenhuma impressora definida para \"{Rotulos.De(tipo)}\".");

        ResponseImpressaoJson resultado = null!;
        for (var i = 0; i < destino.Copias; i++)
        {
            resultado = await ImprimirEm(impressora, cupom, Rotulos.De(tipo));
            if (!resultado.Ok) break;
        }
        return resultado;
    }

    public async Task<ResponseImpressaoJson> ImprimirEm(Impressora impressora, Cupom cupom, string nomeDocumento)
    {
        var driver = drivers.FirstOrDefault(d => d.Tipo == impressora.Tipo);
        if (driver is null)
            return new(StatusImpressao.Erro, $"Tipo de impressora não suportado: {impressora.Tipo}.");

        var trava = Travas.GetOrAdd(impressora.Id, _ => new SemaphoreSlim(1, 1));
        await trava.WaitAsync();
        try
        {
            await driver.Imprimir(impressora, cupom, nomeDocumento);
            return new(StatusImpressao.Impresso, $"Impresso em {impressora.Nome}.");
        }
        catch (System.Exception ex)
        {
            log.LogError(ex, "Falha ao imprimir {Documento} em {Impressora}", nomeDocumento, impressora.Nome);
            return new(StatusImpressao.Erro, $"Falha ao imprimir em {impressora.Nome}: {ex.Message}");
        }
        finally { trava.Release(); }
    }
}
