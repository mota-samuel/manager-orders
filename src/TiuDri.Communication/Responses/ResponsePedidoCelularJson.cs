namespace TiuDri.Communication.Responses;

/// <param name="EnderecoEmUso">O que vai no QR Code (o configurado ou o descoberto na rede).</param>
public record ResponsePedidoCelularJson(bool Ativo, string? CodigoEquipe, string? WifiNome, string? WifiSenha,
    string? EnderecoCardapio, string EnderecoEmUso, IEnumerable<string> EnderecosSugeridos);
