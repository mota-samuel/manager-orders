namespace TiuDri.Communication.Requests;

/// <param name="Gerente">null = manter. Só o computador do caixa pode mudar.</param>
public record RequestAtualizarDispositivoJson(string? Nome, bool Ativo, bool? Gerente = null);
