namespace TiuDri.Communication.Responses;

/// <summary>Tudo para imprimir os cartões das mesas: QR do Wi-Fi e um QR por mesa.</summary>
public record ResponseQrCodesJson(bool Ativo, string Endereco, string NomeLoja, string? Slogan, string? WifiNome, string? WifiSenha,
    string? WifiQrSvg, IEnumerable<ResponseQrCodeMesaJson> Mesas);
