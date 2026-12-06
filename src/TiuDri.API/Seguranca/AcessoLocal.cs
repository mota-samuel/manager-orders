using System.Net;

namespace TiuDri.API.Seguranca;

public static class AcessoLocal
{
    /// <summary>Requisição feita no próprio computador do sistema (o caixa).</summary>
    public static bool Eh(HttpContext ctx) => ctx.Connection.RemoteIpAddress is { } ip && IPAddress.IsLoopback(ip);

    /// <summary>"http://host:porta" como o navegador da equipe enxerga o sistema.</summary>
    public static string Endereco(HttpRequest r) => $"{r.Scheme}://{r.Host}";
}
