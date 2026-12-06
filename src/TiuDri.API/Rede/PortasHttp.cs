using System.Net;
using System.Net.Sockets;

namespace TiuDri.API.Rede;

/// <summary>
/// Porta 80 = endereço sem número (http://tiudri.local). A 5000 continua sempre aberta: cartões de QR
/// e favoritos antigos seguem funcionando. Se a 80 estiver ocupada (IIS, Skype...), fica só a 5000.
/// </summary>
public static class PortasHttp
{
    public const int Padrao = 5000;

    public static IReadOnlyList<int> Escolher(int principal, Func<int, bool>? livre = null)
    {
        livre ??= EstaLivre;
        if (principal <= 0 || principal == Padrao) return [Padrao];
        return livre(principal) ? [principal, Padrao] : [Padrao];
    }

    public static bool EstaLivre(int porta)
    {
        try
        {
            var l = new TcpListener(IPAddress.Any, porta);
            l.Start();
            l.Stop();
            return true;
        }
        catch (SocketException)
        {
            return false;
        }
    }
}
