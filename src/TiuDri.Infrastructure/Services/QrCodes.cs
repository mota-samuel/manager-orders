using System.Net.NetworkInformation;
using System.Net.Sockets;
using QRCoder;
using TiuDri.Domain.Services.Mesas;

namespace TiuDri.Infrastructure.Services;

public class GeradorQrCode : IGeradorQrCode
{
    public string Svg(string conteudo)
    {
        using var dados = QRCodeGenerator.GenerateQrCode(conteudo, QRCodeGenerator.ECCLevel.M);
        // viewBox para o SVG crescer/encolher conforme o cartão.
        return new SvgQRCode(dados).GetGraphic(8, "#000000", "#ffffff", true, SvgQRCode.SizingMode.ViewBoxAttribute);
    }
}

public class EnderecosDaRede : IEnderecosDaRede
{
    public IReadOnlyList<string> Ipv4Locais()
    {
        try
        {
            return NetworkInterface.GetAllNetworkInterfaces()
                .Where(n => n.OperationalStatus == OperationalStatus.Up && n.NetworkInterfaceType != NetworkInterfaceType.Loopback)
                // Wi-Fi e cabo primeiro; adaptadores virtuais (VPN, Hyper-V, WSL) por último.
                .OrderBy(n => n.Description.Contains("virtual", StringComparison.OrdinalIgnoreCase)
                    || n.Name.StartsWith("vEthernet", StringComparison.OrdinalIgnoreCase) ? 1 : 0)
                .SelectMany(n => n.GetIPProperties().UnicastAddresses)
                .Where(a => a.Address.AddressFamily == AddressFamily.InterNetwork)
                .Select(a => a.Address.ToString())
                .Where(ip => !ip.StartsWith("169.254.") && !ip.StartsWith("127."))
                .Distinct().ToList();
        }
        catch (NetworkInformationException)
        {
            return [];
        }
    }
}
