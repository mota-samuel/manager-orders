using TiuDri.Domain.Services.Mesas;

namespace TiuDri.Application.UseCases.Mesas;

/// <summary>
/// Endereço que vai nos QR Codes. Se não foi configurado, usa o mesmo da tela da equipe, trocando
/// "localhost" pelo IP do computador na rede (o celular do cliente não alcança o "localhost" do PC).
/// </summary>
public static class EnderecoDoCardapio
{
    public static string Resolver(Configuracao cfg, IEnderecosDaRede rede, string enderecoDaRequisicao)
    {
        if (!string.IsNullOrWhiteSpace(cfg.EnderecoCardapio)) return cfg.EnderecoCardapio!;
        if (!Uri.TryCreate(enderecoDaRequisicao, UriKind.Absolute, out var uri)) return enderecoDaRequisicao.TrimEnd('/');
        var b = new UriBuilder(uri) { Path = "", Query = "", Fragment = "" };
        if (uri.IsLoopback && rede.Ipv4Locais().FirstOrDefault() is { } ip) b.Host = ip;
        return b.Uri.GetLeftPart(UriPartial.Authority);
    }

    public static IReadOnlyList<string> Sugeridos(IEnderecosDaRede rede, string enderecoDaRequisicao)
    {
        var porta = Uri.TryCreate(enderecoDaRequisicao, UriKind.Absolute, out var uri) ? uri.Port : 5000;
        return rede.Ipv4Locais().Select(ip => $"http://{ip}:{porta}").ToList();
    }

    /// <summary>Link curto que vai no QR da mesa.</summary>
    public static string LinkDaMesa(string endereco, Configuracao cfg, int mesa) =>
        $"{endereco}/m/{mesa}/{TokenMesa.Gerar(cfg.GarantirChaveQrCode(), mesa)}";

    /// <summary>Formato padrão de QR de Wi-Fi (Android e iPhone conectam pela câmera).</summary>
    public static string? QrWifi(Configuracao cfg)
    {
        if (string.IsNullOrWhiteSpace(cfg.WifiNome)) return null;
        static string Esc(string s) => string.Concat(s.Select(ch => @"\;,:""".Contains(ch) ? $"\\{ch}" : ch.ToString()));
        return string.IsNullOrEmpty(cfg.WifiSenha)
            ? $"WIFI:T:nopass;S:{Esc(cfg.WifiNome!)};;"
            : $"WIFI:T:WPA;S:{Esc(cfg.WifiNome!)};P:{Esc(cfg.WifiSenha!)};;";
    }
}
