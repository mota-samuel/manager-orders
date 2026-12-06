using System.Collections.Concurrent;
using System.Net.Sockets;
using Microsoft.EntityFrameworkCore;
using TiuDri.Web.Data;
using TiuDri.Web.Domain;

namespace TiuDri.Web.Impressao;

public enum StatusImpressao { Impresso, SemImpressora, Erro }

public record ResultadoImpressao(StatusImpressao Status, string Mensagem)
{
    public bool Ok => Status != StatusImpressao.Erro;
}

public class ServicoImpressao(AppDbContext db, ILogger<ServicoImpressao> log, IWebHostEnvironment env)
{
    // Evita que dois pedidos sejam enviados ao mesmo tempo para a mesma impressora.
    private static readonly ConcurrentDictionary<int, SemaphoreSlim> Travas = new();

    /// <summary>Descobre a impressora configurada para o tipo de documento.</summary>
    public async Task<(Impressora? Impressora, int Copias)> DestinoDe(TipoDocumento tipo)
    {
        var d = await db.DestinosImpressao.Include(x => x.Impressora).FirstOrDefaultAsync(x => x.Tipo == tipo);
        return (d?.Impressora, Math.Max(1, d?.Copias ?? 1));
    }

    public async Task<int> ColunasPara(TipoDocumento tipo) => (await DestinoDe(tipo)).Impressora?.Colunas ?? 48;

    public async Task<ResultadoImpressao> Imprimir(TipoDocumento tipo, Cupom cupom)
    {
        var (imp, copias) = await DestinoDe(tipo);
        if (imp is null)
            return new(StatusImpressao.SemImpressora, $"Nenhuma impressora definida para \"{Rotulos.De(tipo)}\".");
        var r = ResultadoOk(imp);
        for (var i = 0; i < copias && r.Ok; i++)
            r = await ImprimirEm(imp, cupom, Rotulos.De(tipo));
        return r;
    }

    private static ResultadoImpressao ResultadoOk(Impressora imp) => new(StatusImpressao.Impresso, $"Impresso em {imp.Nome}.");

    public async Task<ResultadoImpressao> ImprimirEm(Impressora imp, Cupom cupom, string nomeDocumento)
    {
        var trava = Travas.GetOrAdd(imp.Id, _ => new SemaphoreSlim(1, 1));
        await trava.WaitAsync();
        try
        {
            switch (imp.Tipo)
            {
                case TipoImpressora.Windows:
                    var dados = EscPos.Gerar(cupom, imp.RemoverAcentos, imp.CortarPapel);
                    await Task.Run(() =>
                    {
                        if (!OperatingSystem.IsWindows())
                            throw new PlatformNotSupportedException("Impressora do Windows só funciona com o sistema rodando no Windows.");
                        WindowsRaw.Enviar(imp.Destino, $"TiuDri - {nomeDocumento}", dados);
                    });
                    break;

                case TipoImpressora.Rede:
                    var (host, porta) = SepararEndereco(imp.Destino);
                    using (var tcp = new TcpClient())
                    {
                        using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(5));
                        await tcp.ConnectAsync(host, porta, cts.Token);
                        await tcp.GetStream().WriteAsync(EscPos.Gerar(cupom, imp.RemoverAcentos, imp.CortarPapel), cts.Token);
                    }
                    break;

                case TipoImpressora.Arquivo:
                    var pasta = Path.IsPathRooted(imp.Destino) ? imp.Destino : Path.Combine(env.ContentRootPath, imp.Destino);
                    Directory.CreateDirectory(pasta);
                    var nome = $"{DateTime.Now:yyyyMMdd-HHmmss-fff}-{Guid.NewGuid().ToString()[..4]}.txt";
                    var texto = imp.RemoverAcentos ? Cupom.SemAcentos(cupom.ParaTexto()) : cupom.ParaTexto();
                    await File.WriteAllTextAsync(Path.Combine(pasta, nome), $"[{nomeDocumento}]\n{texto}");
                    break;
            }
            return ResultadoOk(imp);
        }
        catch (Exception ex)
        {
            log.LogError(ex, "Falha ao imprimir {Documento} em {Impressora}", nomeDocumento, imp.Nome);
            return new(StatusImpressao.Erro, $"Falha ao imprimir em {imp.Nome}: {ex.Message}");
        }
        finally { trava.Release(); }
    }

    private static (string, int) SepararEndereco(string destino)
    {
        var partes = destino.Trim().Split(':');
        return (partes[0], partes.Length > 1 && int.TryParse(partes[1], out var p) ? p : 9100);
    }

    public static List<string> ImpressorasDoSistema() =>
        OperatingSystem.IsWindows() ? WindowsRaw.Listar() : new();
}
