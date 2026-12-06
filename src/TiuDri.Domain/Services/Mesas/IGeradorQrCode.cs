namespace TiuDri.Domain.Services.Mesas;

public interface IGeradorQrCode
{
    /// <summary>QR Code em SVG, pronto para colocar na página de impressão.</summary>
    string Svg(string conteudo);
}

/// <summary>Endereços desta máquina na rede local, para montar o link do QR Code.</summary>
public interface IEnderecosDaRede
{
    IReadOnlyList<string> Ipv4Locais();
}
