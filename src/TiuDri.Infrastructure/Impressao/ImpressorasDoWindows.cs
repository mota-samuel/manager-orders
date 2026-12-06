using TiuDri.Domain.Services.Impressao;

namespace TiuDri.Infrastructure.Impressao;

public class ImpressorasDoWindows : IImpressorasDoSistema
{
    public bool Disponivel => OperatingSystem.IsWindows();

    public IReadOnlyList<string> Listar() => OperatingSystem.IsWindows() ? WindowsRaw.Listar() : [];
}
