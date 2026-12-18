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

    /// <summary>Pessoa cadastrada que usa o aparelho. Nome e nível vêm dela.</summary>
    public int? PessoaId { get; private set; }
    /// <summary>Aparelhos antigos (de antes das pessoas) já ficam aprovados.</summary>
    public SituacaoAparelho Situacao { get; private set; }
    public DateTime? PedidoEm { get; private set; }
    /// <summary>Quem liberou: "PIN", "Computador do caixa" ou o nome do gerente.</summary>
    public string? AprovadoPor { get; private set; }
    public DateTime? AprovadoEm { get; private set; }
    public DateTime? UltimoAcesso { get; private set; }

    /// <summary>Pedido de acesso que não foi respondido a tempo deixa de valer (o celular pede de novo).</summary>
    public static readonly TimeSpan ValidadeDoPedido = TimeSpan.FromMinutes(10);

    private Dispositivo() { }

    /// <summary>
    /// Token reservado do "Caixa": o computador do sistema sem ninguém logado. Nunca vai em cookie;
    /// o servidor só o usa para requisições do próprio computador.
    /// </summary>
    public const string TokenComputadorDoCaixa = "computador-do-caixa";

    /// <summary>O computador do caixa abre sem login, com acesso de caixa. Gerente só com nome + PIN.</summary>
    public static Dispositivo ComputadorDoCaixa(DateTime agora) => new()
    {
        Token = TokenComputadorDoCaixa,
        Nome = "Caixa",
        CriadoEm = agora,
        Nivel = NivelAcesso.Caixa,
        Situacao = SituacaoAparelho.Aprovado,
        AprovadoPor = "Computador do caixa",
        AprovadoEm = agora,
    };

    /// <summary>Aparelho novo de uma pessoa: entra na hora (PIN ou computador do caixa) ou fica esperando aprovação.</summary>
    public static Dispositivo DaPessoa(Pessoa pessoa, string token, string? ip, string? userAgent, DateTime agora, string? aprovadoPor)
    {
        var d = new Dispositivo
        {
            Token = token,
            IpPrimeiroAcesso = ip,
            UserAgent = Guarda.TextoOpcional(userAgent, 300),
            CriadoEm = agora,
            PedidoEm = agora,
            Situacao = SituacaoAparelho.Pendente,
        };
        d.Vincular(pessoa);
        if (aprovadoPor is not null) d.Aprovar(aprovadoPor, agora);
        return d;
    }

    public bool Pendente(DateTime agora) => Situacao == SituacaoAparelho.Pendente && !Expirado(agora);
    public bool Expirado(DateTime agora) =>
        Situacao == SituacaoAparelho.Pendente && agora - (PedidoEm ?? CriadoEm) > ValidadeDoPedido;

    public void Aprovar(string por, DateTime agora)
    {
        if (Situacao != SituacaoAparelho.Pendente || Expirado(agora))
            throw new TiuDri.Exception.ExceptionBase.RegraDeNegocioException(MensagensDeErro.PEDIDO_ACESSO_NAO_PENDENTE);
        Situacao = SituacaoAparelho.Aprovado;
        AprovadoPor = Guarda.TextoOpcional(por, TamanhoMaximoNome);
        AprovadoEm = agora;
        UltimoAcesso = agora;
    }

    public void Recusar()
    {
        if (Situacao != SituacaoAparelho.Pendente)
            throw new TiuDri.Exception.ExceptionBase.RegraDeNegocioException(MensagensDeErro.PEDIDO_ACESSO_NAO_PENDENTE);
        Situacao = SituacaoAparelho.Recusado;
    }

    /// <summary>Liga o aparelho à pessoa: passa a usar o nome e o nível dela.</summary>
    public void Vincular(Pessoa pessoa)
    {
        PessoaId = pessoa.Id == 0 ? PessoaId : pessoa.Id;
        Pessoa = pessoa;
        Nome = pessoa.Nome;
        Nivel = pessoa.Nivel;
        if (!pessoa.Ativa) Ativo = false;
    }

    /// <summary>Só para o EF gravar o vínculo de uma pessoa recém-cadastrada.</summary>
    public Pessoa? Pessoa { get; private set; }

    public void Ativar(bool ativo) => Ativo = ativo;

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
