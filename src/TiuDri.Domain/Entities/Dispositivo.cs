using TiuDri.Domain.Comum;
using TiuDri.Domain.Enums;
using TiuDri.Exception;

namespace TiuDri.Domain.Entities;

/// <summary>Aparelho (celular, tablet, PC) identificado pelo nome de quem o usa.</summary>
public class Dispositivo : Entidade
{
    public const int TamanhoMaximoNome = 40;

    public string Token { get; private set; } = "";
    public string Nome { get; private set; } = "";
    public string? IpPrimeiroAcesso { get; private set; }
    public string? UserAgent { get; private set; }
    public DateTime CriadoEm { get; private set; }
    public bool Ativo { get; private set; } = true;
    /// <summary>
    /// Equipe: só a tela de pedidos. Caixa: também recebe e fecha conta. Gerente: tudo.
    /// O computador do sistema é sempre gerente, seja qual for o nível gravado.
    /// </summary>
    public NivelAcesso Nivel { get; private set; }

    private Dispositivo() { }

    public static Dispositivo Registrar(string nome, string token, string? ip, string? userAgent, DateTime agora) => new()
    {
        Nome = Guarda.Texto(nome, TamanhoMaximoNome, MensagensDeErro.NOME_OBRIGATORIO),
        Token = token,
        IpPrimeiroAcesso = ip,
        UserAgent = Guarda.TextoOpcional(userAgent, 300),
        CriadoEm = agora,
    };

    public void Atualizar(string nome, bool ativo, NivelAcesso? nivel = null)
    {
        if (nivel is { } n && !Enum.IsDefined(n)) throw new TiuDri.Exception.ExceptionBase.RegraDeNegocioException(MensagensDeErro.NIVEL_INVALIDO);
        Nome = Guarda.Texto(nome, TamanhoMaximoNome, MensagensDeErro.NOME_OBRIGATORIO);
        Ativo = ativo;
        Nivel = nivel ?? Nivel;
    }
}
