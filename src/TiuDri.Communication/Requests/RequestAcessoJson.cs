using TiuDri.Communication.Enums;

namespace TiuDri.Communication.Requests;

/// <param name="Pin">Caixa e gerente: entra na hora. Vazio: pede aprovação ao caixa.</param>
public record RequestEntrarJson(int PessoaId, string? Pin = null);

/// <param name="Pin">Vazio = manter o atual. Obrigatório para caixa e gerente.</param>
public record RequestPessoaJson(string? Nome, string? Telefone, NivelAcesso Nivel, bool Ativa = true, string? Pin = null);
