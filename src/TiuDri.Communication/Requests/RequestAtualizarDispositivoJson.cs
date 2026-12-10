using TiuDri.Communication.Enums;

namespace TiuDri.Communication.Requests;

/// <param name="Nivel">null = manter. Só o computador do caixa pode mudar.</param>
public record RequestAtualizarDispositivoJson(string? Nome, bool Ativo, NivelAcesso? Nivel = null);
