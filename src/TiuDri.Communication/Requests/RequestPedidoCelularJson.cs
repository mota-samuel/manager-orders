namespace TiuDri.Communication.Requests;

public record RequestPedidoCelularJson(bool Ativo, string? CodigoEquipe, string? WifiNome, string? WifiSenha, string? EnderecoCardapio);
