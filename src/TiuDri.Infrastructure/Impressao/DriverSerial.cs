using System.IO.Ports;
using TiuDri.Domain.Entities;
using TiuDri.Domain.Enums;
using TiuDri.Domain.Impressao;
using TiuDri.Domain.Services.Impressao;

namespace TiuDri.Infrastructure.Impressao;

/// <summary>
/// Impressora em porta COM. É o caminho da impressora Bluetooth (ex.: JP-58H): depois de parear no
/// Windows, ele cria uma porta COM de saída, e o sistema manda o ESC/POS direto nela.
/// Destino: "COM5" ou "COM5:9600" (a velocidade só importa em cabo serial de verdade).
/// </summary>
public class DriverSerial : IDriverImpressora
{
    private const int VelocidadePadrao = 9600;
    // Uma porta COM só aceita uma conexão por vez: impressões simultâneas esperam a vez.
    private static readonly SemaphoreSlim Fila = new(1, 1);

    public TipoImpressora Tipo => TipoImpressora.Serial;

    public async Task Imprimir(Impressora impressora, Cupom cupom, string nomeDocumento)
    {
        var (porta, velocidade) = LerDestino(impressora.Destino);
        var dados = EscPos.Gerar(cupom, impressora);

        await Fila.WaitAsync();
        try
        {
            await Task.Run(() => Enviar(porta, velocidade, dados));
        }
        catch (UnauthorizedAccessException)
        {
            throw new IOException($"a porta {porta} está ocupada por outro programa (ou a impressora não está pareada). "
                + "Feche outros programas que usam a impressora e confira se ela está ligada.");
        }
        catch (FileNotFoundException)
        {
            throw new IOException($"a porta {porta} não existe neste computador. Confira em Bluetooth → Mais opções → Portas COM.");
        }
        catch (TimeoutException)
        {
            throw new IOException("a impressora não respondeu. Ela está ligada, com papel e perto do computador?");
        }
        finally
        {
            Fila.Release();
        }
    }

    private static void Enviar(string porta, int velocidade, byte[] dados)
    {
        using var serial = new SerialPort(porta, velocidade)
        {
            WriteTimeout = 15000,
            Handshake = Handshake.None,
            DtrEnable = true,
            RtsEnable = true,
        };
        serial.Open();
        serial.Write(dados, 0, dados.Length);
        // Bluetooth é lento: espera o buffer esvaziar antes de fechar, senão o fim do cupom se perde.
        var limite = DateTime.UtcNow.AddSeconds(15);
        while (serial.BytesToWrite > 0 && DateTime.UtcNow < limite) Thread.Sleep(50);
        Thread.Sleep(300);
    }

    public static (string Porta, int Velocidade) LerDestino(string destino)
    {
        var partes = destino.Trim().Split(':', 2);
        var velocidade = partes.Length > 1 && int.TryParse(partes[1], out var v) && v > 0 ? v : VelocidadePadrao;
        var porta = partes[0].Trim();
        // "com5" → "COM5" no Windows; caminhos do Linux (/dev/rfcomm0) ficam como estão.
        if (porta.StartsWith("com", StringComparison.OrdinalIgnoreCase)) porta = porta.ToUpperInvariant();
        return (porta, velocidade);
    }
}
