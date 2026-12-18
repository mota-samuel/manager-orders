namespace TiuDri.Communication.Responses;

/// <param name="Gerente">Pode usar as telas de gerência (pessoa de nível gerente).</param>
/// <param name="Local">É o computador do caixa.</param>
/// <param name="Caixa">Pode receber e fechar conta (gerente e o computador do caixa também podem).</param>
/// <param name="PessoaId">Pessoa cadastrada que usa o aparelho (null: aparelho antigo ou computador do caixa sem pessoa).</param>
public record ResponseDispositivoJson(int Id, string Nome, bool Gerente = false, bool Local = false, bool Caixa = false, int? PessoaId = null);
