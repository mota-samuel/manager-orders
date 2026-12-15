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

    // Pedido pelo celular (QR Code na mesa)
    public bool PedidoPeloCelular { get; private set; }
    /// <summary>PIN pedido para cadastrar um aparelho da equipe (os clientes usam o mesmo Wi-Fi).</summary>
    public string? CodigoEquipe { get; private set; }
    public string? WifiNome { get; private set; }
    public string? WifiSenha { get; private set; }
    /// <summary>Endereço que vai no QR Code, ex.: http://192.168.0.10:5000. Vazio = descobre sozinho.</summary>
    public string? EnderecoCardapio { get; private set; }
    /// <summary>Chave dos códigos das mesas. Trocar invalida todos os cartões impressos.</summary>
    public string? ChaveQrCode { get; private set; }

    // Pix: QR Code com o valor na tela de fechamento e na pré-conta.
    public TipoChavePix? PixTipo { get; private set; }
    /// <summary>Chave já no formato do Pix (celular com +55, CPF/CNPJ só números).</summary>
    public string? PixChave { get; private set; }
    /// <summary>Nome do recebedor como está no banco (sem acento, até 25 letras).</summary>
    public string? PixNome { get; private set; }
    public string? PixCidade { get; private set; }
    public bool PixAtivo => PixChave is not null;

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

    public void AtualizarPedidoPeloCelular(bool ativo, string? codigoEquipe, string? wifiNome, string? wifiSenha, string? endereco)
    {
        var codigo = string.IsNullOrWhiteSpace(codigoEquipe) ? null : codigoEquipe.Trim();
        if (codigo is not null && (codigo.Length is < 4 or > 8 || !codigo.All(char.IsAsciiDigit)))
            throw new RegraDeNegocioException(MensagensDeErro.CODIGO_EQUIPE_INVALIDO);
        // O código da equipe protegia o cadastro de celulares; hoje a equipe entra pelo nome (PIN ou aprovação),
        // então ele é opcional e fica só por compatibilidade.

        var end = Guarda.TextoOpcional(endereco, 120)?.TrimEnd('/');
        if (end is not null && !(Uri.TryCreate(end, UriKind.Absolute, out var uri) && uri.Scheme is "http" or "https"))
            throw new RegraDeNegocioException(MensagensDeErro.ENDERECO_CARDAPIO_INVALIDO);

        PedidoPeloCelular = ativo;
        CodigoEquipe = codigo;
        WifiNome = Guarda.TextoOpcional(wifiNome, 32);
        WifiSenha = Guarda.TextoOpcional(wifiSenha, 63);
        EnderecoCardapio = end;
        GarantirChaveQrCode();
    }

    /// <summary>Chave vazia desliga o Pix.</summary>
    public void AtualizarPix(TipoChavePix tipo, string? chave, string? nome, string? cidade)
    {
        if (string.IsNullOrWhiteSpace(chave))
        {
            PixTipo = null; PixChave = null; PixNome = null; PixCidade = null;
            return;
        }
        var chaveNormal = Pix.NormalizarChave(tipo, chave);
        var nomeLimpo = Pix.Limpar(nome ?? "", Pix.TamanhoMaximoNome);
        var cidadeLimpa = Pix.Limpar(cidade ?? "", Pix.TamanhoMaximoCidade);
        if (nomeLimpo.Length == 0 || cidadeLimpa.Length == 0)
            throw new RegraDeNegocioException(MensagensDeErro.PIX_NOME_CIDADE_OBRIGATORIOS);
        (PixTipo, PixChave, PixNome, PixCidade) = (tipo, chaveNormal, nomeLimpo, cidadeLimpa);
    }

    /// <summary>Texto do QR Code do Pix com o valor; nulo se o Pix não está configurado.</summary>
    public string? PixCopiaECola(decimal valor, string? identificacao = null) =>
        PixChave is null || valor <= 0 ? null : Pix.CopiaECola(PixChave, PixNome!, PixCidade!, valor, identificacao);

    public string? PixChaveParaExibir => PixChave is null ? null : Pix.ChaveParaExibir(PixTipo ?? TipoChavePix.Aleatoria, PixChave);

    public string GarantirChaveQrCode() => ChaveQrCode ??= TokenMesa.NovaChave();

    public void GerarNovosQrCodes() => ChaveQrCode = TokenMesa.NovaChave();

    public bool MesaValida(int mesa, string? token) =>
        PedidoPeloCelular && mesa >= 1 && mesa <= QuantidadeMesas && ChaveQrCode is not null && TokenMesa.Valido(ChaveQrCode, mesa, token);

    /// <summary>Cadastro de aparelho da equipe: com PIN definido, só entra quem souber.</summary>
    public bool CodigoEquipeConfere(string? informado) =>
        CodigoEquipe is null || string.Equals(CodigoEquipe, informado?.Trim(), StringComparison.Ordinal);

    public void ValidarLocal(TipoComanda tipo, int? mesa)
    {
        if (tipo == TipoComanda.Mesa && (mesa is null || mesa < 1 || mesa > QuantidadeMesas))
            throw new RegraDeNegocioException(string.Format(MensagensDeErro.MESA_INVALIDA, QuantidadeMesas));
    }
}
