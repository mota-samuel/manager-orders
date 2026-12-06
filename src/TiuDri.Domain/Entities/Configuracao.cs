using TiuDri.Domain.Comum;
using TiuDri.Domain.Enums;
using TiuDri.Exception;
using TiuDri.Exception.ExceptionBase;

namespace TiuDri.Domain.Entities;

/// <summary>Configurações gerais da lanchonete (registro único).</summary>
public class Configuracao : Entidade
{
    public const int IdUnico = 1;

    public const string SloganPadrao = "Irmão bem ti vi";

    public string NomeLoja { get; private set; } = "Tiu Dri Lanches";
    /// <summary>Sai logo abaixo do nome no cabeçalho da pré-conta e do comprovante.</summary>
    public string? Slogan { get; private set; } = SloganPadrao;
    public int QuantidadeMesas { get; private set; } = 10;
    public decimal TaxaServicoPercentual { get; private set; }
    public string? MensagemRodape { get; private set; } = "Obrigado pela preferência!";

    private Configuracao() { }

    public static Configuracao Padrao() => new() { Id = IdUnico };

    public void Atualizar(string nomeLoja, int quantidadeMesas, decimal taxaServicoPercentual, string? mensagemRodape, int? maiorMesaEmUso, string? slogan)
    {
        if (quantidadeMesas is < 0 or > 200) throw new RegraDeNegocioException(MensagensDeErro.QUANTIDADE_MESAS_INVALIDA);
        if (taxaServicoPercentual is < 0 or > 100) throw new RegraDeNegocioException(MensagensDeErro.TAXA_SERVICO_INVALIDA);
        if (maiorMesaEmUso > quantidadeMesas)
            throw new RegraDeNegocioException(string.Format(MensagensDeErro.MESA_EM_USO, maiorMesaEmUso));

        NomeLoja = Guarda.Texto(nomeLoja, 60, MensagensDeErro.NOME_LOJA_OBRIGATORIO);
        QuantidadeMesas = quantidadeMesas;
        TaxaServicoPercentual = taxaServicoPercentual;
        MensagemRodape = Guarda.TextoOpcional(mensagemRodape, 120);
        Slogan = Guarda.TextoOpcional(slogan, 60);
    }

    public void ValidarLocal(TipoComanda tipo, int? mesa)
    {
        if (tipo == TipoComanda.Mesa && (mesa is null || mesa < 1 || mesa > QuantidadeMesas))
            throw new RegraDeNegocioException(string.Format(MensagensDeErro.MESA_INVALIDA, QuantidadeMesas));
    }
}
