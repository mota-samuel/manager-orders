using System.Net.Sockets;
using TiuDri.Domain.Entities;
using TiuDri.Domain.Enums;
using TiuDri.Domain.Impressao;
using TiuDri.Domain.Services.Impressao;

namespace TiuDri.Infrastructure.Impressao;

/// <summary>Impressora de rede: ESC/POS direto na porta TCP (padrão 9100).</summary>
public class DriverRede : IDriverImpressora
{
    public TipoImpressora Tipo => TipoImpressora.Rede;

    public async Task Imprimir(Impressora impressora, Cupom cupom, string nomeDocumento)
    {
        var partes = impressora.Destino.Trim().Split(':');
        var porta = partes.Length > 1 && int.TryParse(partes[1], out var p) ? p : 9100;

        using var tcp = new TcpClient();
        using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(5));
        await tcp.ConnectAsync(partes[0], porta, cts.Token);
        await tcp.GetStream().WriteAsync(EscPos.Gerar(cupom, impressora.RemoverAcentos, impressora.CortarPapel), cts.Token);
    }
}
