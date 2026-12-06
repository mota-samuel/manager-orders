namespace TiuDri.Communication.Responses;

/// <summary>Como os aparelhos da equipe acham o sistema na rede da loja.</summary>
/// <param name="EnderecoPeloNome">Ex.: http://tiudri.local (null se o nome estiver desligado).</param>
/// <param name="NomeRespondendo">O computador está respondendo pelo nome agora.</param>
/// <param name="Problema">Motivo de o nome não estar funcionando.</param>
/// <param name="EnderecosPeloIp">Reserva, funciona sempre: ex.: http://192.168.0.10</param>
public record ResponseAcessoRedeJson(string? EnderecoPeloNome, bool NomeRespondendo, string? Problema, IEnumerable<string> EnderecosPeloIp);
