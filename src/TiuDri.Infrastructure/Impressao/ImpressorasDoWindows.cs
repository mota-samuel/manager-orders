using System.IO.Ports;
using TiuDri.Domain.Services.Impressao;

namespace TiuDri.Infrastructure.Impressao;

public class ImpressorasDoWindows : IImpressorasDoSistema
{
    public bool Disponivel => OperatingSystem.IsWindows();

    public IReadOnlyList<string> Listar() => OperatingSystem.IsWindows() ? WindowsRaw.Listar() : [];

    public IReadOnlyList<string> ListarPortasSerie()
    {
        try
        {
            return SerialPort.GetPortNames().Distinct()
                .OrderBy(p => p.Length).ThenBy(p => p, StringComparer.OrdinalIgnoreCase).ToList();
        }
        catch (System.Exception) { return []; }
    }
}
