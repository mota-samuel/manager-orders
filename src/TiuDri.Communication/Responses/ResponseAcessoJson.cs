using TiuDri.Communication.Enums;

namespace TiuDri.Communication.Responses;

/// <summary>Nome na lista da tela de entrada.</summary>
public record ResponsePessoaAcessoJson(int Id, string Nome, bool TemPin);

/// <param name="Local">É o computador do caixa (entra direto).</param>
public record ResponseInfoAcessoJson(bool Local, List<ResponsePessoaAcessoJson> Pessoas);

/// <param name="Situacao">Nenhum, Pendente, Aprovado, Recusado ou Expirado.</param>
public record ResponseSituacaoAcessoJson(string Situacao, string? Nome = null);

/// <summary>Aparelho novo esperando aprovação.</summary>
public record ResponsePedidoAcessoJson(int Id, string Nome, NivelAcesso Nivel, string? UserAgent, DateTime PedidoEm, bool PodeAprovar);

public record ResponsePessoaJson(int Id, string Nome, string? Telefone, NivelAcesso Nivel, bool Ativa, bool TemPin,
    int Aparelhos, DateTime? UltimoAcesso, bool Bloqueada);
