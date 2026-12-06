using TiuDri.Domain.Comum;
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
    /// Gerente acessa tudo (histórico, cardápio, configurações, fechar conta). Os demais só a tela de pedidos.
    /// O computador do caixa é sempre gerente, mesmo sem esta marcação.
    /// </summary>
    public bool Gerente { get; private set; }

    private Dispositivo() { }

    public static Dispositivo Registrar(string nome, string token, string? ip, string? userAgent, DateTime agora) => new()
    {
        Nome = Guarda.Texto(nome, TamanhoMaximoNome, MensagensDeErro.NOME_OBRIGATORIO),
        Token = token,
        IpPrimeiroAcesso = ip,
        UserAgent = Guarda.TextoOpcional(userAgent, 300),
        CriadoEm = agora,
    };

    public void Atualizar(string nome, bool ativo, bool? gerente = null)
    {
        Nome = Guarda.Texto(nome, TamanhoMaximoNome, MensagensDeErro.NOME_OBRIGATORIO);
        Ativo = ativo;
        Gerente = gerente ?? Gerente;
    }
}
