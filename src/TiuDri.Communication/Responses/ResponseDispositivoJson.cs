namespace TiuDri.Communication.Responses;

/// <param name="Gerente">Pode usar as telas de gerência (o caixa sempre pode).</param>
/// <param name="Local">É o computador do caixa.</param>
/// <param name="Caixa">Pode receber e fechar conta (gerente e o computador do caixa também podem).</param>
public record ResponseDispositivoJson(int Id, string Nome, bool Gerente = false, bool Local = false, bool Caixa = false);
