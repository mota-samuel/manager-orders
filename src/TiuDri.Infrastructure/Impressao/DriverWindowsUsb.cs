using TiuDri.Domain.Entities;
using TiuDri.Domain.Enums;
using TiuDri.Domain.Impressao;
using TiuDri.Domain.Services.Impressao;

namespace TiuDri.Infrastructure.Impressao;

/// <summary>Impressora USB instalada no Windows (ex.: Epson TM-T20X): ESC/POS em modo RAW pelo spooler.</summary>
public class DriverWindowsUsb : IDriverImpressora
{
    public TipoImpressora Tipo => TipoImpressora.Windows;

    public Task Imprimir(Impressora impressora, Cupom cupom, string nomeDocumento)
    {
        var dados = EscPos.Gerar(cupom, impressora.RemoverAcentos, impressora.CortarPapel);
        return Task.Run(() =>
        {
            if (!OperatingSystem.IsWindows())
                throw new PlatformNotSupportedException("Impressora do Windows só funciona com o sistema rodando no Windows.");
            WindowsRaw.Enviar(impressora.Destino, $"TiuDri - {nomeDocumento}", dados);
        });
    }
}
