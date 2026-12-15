using TiuDri.Communication.Enums;

namespace TiuDri.Communication.Requests;

/// <param name="Nivel">null = manter. Só o computador do caixa pode mudar.</param>
/// <param name="PessoaId">Liga o aparelho a uma pessoa cadastrada (nome e nível passam a vir dela).</param>
public record RequestAtualizarDispositivoJson(string? Nome, bool Ativo, NivelAcesso? Nivel = null, int? PessoaId = null);
