using System.Globalization;
using System.Text;
using TiuDri.Domain.Enums;
using TiuDri.Domain.Impressao;
using TiuDri.Exception;
using TiuDri.Exception.ExceptionBase;

namespace TiuDri.Domain.Comum;

/// <summary>
/// Pix "copia e cola" estático com valor (BR Code, padrão EMV do Banco Central). É o mesmo texto que vira
/// o QR Code: o cliente escaneia e o valor já vem preenchido. Não passa por banco nenhum, então o sistema
/// não fica sabendo do pagamento: o caixa confere no app do banco.
/// </summary>
public static class Pix
{
    public const int TamanhoMaximoNome = 25;
    public const int TamanhoMaximoCidade = 15;
    public const int TamanhoMaximoTxid = 25;

    /// <summary>Deixa a chave no formato que o Pix exige (celular com +55, CPF/CNPJ só números...).</summary>
    public static string NormalizarChave(TipoChavePix tipo, string? chave)
    {
        var texto = (chave ?? "").Trim();
        var digitos = new string(texto.Where(char.IsAsciiDigit).ToArray());
        string? resultado = tipo switch
        {
            // (19) 99999-9999 → +5519999999999. Com 12–13 dígitos começando por 55, o país já veio junto.
            TipoChavePix.Celular => digitos.Length is 10 or 11 ? "+55" + digitos
                : digitos.Length is 12 or 13 && digitos.StartsWith("55") ? "+" + digitos : null,
            TipoChavePix.Cpf => digitos.Length == 11 ? digitos : null,
            TipoChavePix.Cnpj => digitos.Length == 14 ? digitos : null,
            TipoChavePix.Email => texto.Length <= 77 && texto.Count(c => c == '@') == 1 && !texto.Contains(' ')
                && texto.IndexOf('@') is > 0 and var arroba && arroba < texto.Length - 1 ? texto.ToLowerInvariant() : null,
            TipoChavePix.Aleatoria => Guid.TryParse(texto, out var g) ? g.ToString("D") : null,
            _ => null,
        };
        return resultado ?? throw new RegraDeNegocioException(MensagensDeErro.CHAVE_PIX_INVALIDA);
    }

    /// <summary>Nome e cidade vão sem acento, em maiúsculas e cortados no tamanho que o padrão permite.</summary>
    public static string Limpar(string texto, int tamanho)
    {
        var sb = new StringBuilder();
        foreach (var c in Cupom.SemAcentos(texto).ToUpperInvariant())
            if (char.IsAsciiLetterOrDigit(c) || c == ' ') sb.Append(c);
        var limpo = string.Join(' ', sb.ToString().Split(' ', StringSplitOptions.RemoveEmptyEntries));
        return limpo.Length > tamanho ? limpo[..tamanho].TrimEnd() : limpo;
    }

    /// <summary>Identificador que aparece no extrato do banco (ex.: "COMANDA123"). Só letras e números.</summary>
    public static string Txid(string? texto)
    {
        var t = new string((texto ?? "").Where(char.IsAsciiLetterOrDigit).ToArray());
        if (t.Length == 0) return "***";
        return t.Length > TamanhoMaximoTxid ? t[..TamanhoMaximoTxid] : t;
    }

    /// <summary>Monta o texto do BR Code (chave já normalizada; nome e cidade já limpos).</summary>
    public static string CopiaECola(string chave, string nome, string cidade, decimal valor, string? txid = null)
    {
        if (valor <= 0) throw new RegraDeNegocioException(MensagensDeErro.VALOR_PIX_INVALIDO);
        var sb = new StringBuilder();
        sb.Append(Campo("00", "01"));                                              // versão do formato
        sb.Append(Campo("26", Campo("00", "br.gov.bcb.pix") + Campo("01", chave))); // conta Pix
        sb.Append(Campo("52", "0000"));                                            // categoria (não informada)
        sb.Append(Campo("53", "986"));                                             // moeda: real
        sb.Append(Campo("54", Math.Round(valor, 2).ToString("0.00", CultureInfo.InvariantCulture)));
        sb.Append(Campo("58", "BR"));
        sb.Append(Campo("59", nome));
        sb.Append(Campo("60", cidade));
        sb.Append(Campo("62", Campo("05", Txid(txid))));
        sb.Append("6304");                                                         // CRC, calculado sobre tudo antes dele
        sb.Append(Crc16(sb.ToString()).ToString("X4"));
        return sb.ToString();
    }

    private static string Campo(string id, string valor)
    {
        if (valor.Length > 99) throw new RegraDeNegocioException(MensagensDeErro.CHAVE_PIX_INVALIDA);
        return id + valor.Length.ToString("00") + valor;
    }

    /// <summary>CRC16-CCITT (polinômio 0x1021, início 0xFFFF), como o padrão do Pix pede.</summary>
    public static ushort Crc16(string texto)
    {
        ushort crc = 0xFFFF;
        foreach (var b in Encoding.UTF8.GetBytes(texto))
        {
            crc ^= (ushort)(b << 8);
            for (var i = 0; i < 8; i++)
                crc = (crc & 0x8000) != 0 ? (ushort)((crc << 1) ^ 0x1021) : (ushort)(crc << 1);
        }
        return crc;
    }

    /// <summary>Chave para mostrar a pessoas: (19) 99999-9999, 123.456.789-00, etc.</summary>
    public static string ChaveParaExibir(TipoChavePix tipo, string chave) => tipo switch
    {
        TipoChavePix.Celular when chave.Length == 14 => $"({chave[3..5]}) {chave[5..10]}-{chave[10..]}",
        TipoChavePix.Celular when chave.Length == 13 => $"({chave[3..5]}) {chave[5..9]}-{chave[9..]}",
        TipoChavePix.Cpf => $"{chave[..3]}.{chave[3..6]}.{chave[6..9]}-{chave[9..]}",
        TipoChavePix.Cnpj => $"{chave[..2]}.{chave[2..5]}.{chave[5..8]}/{chave[8..12]}-{chave[12..]}",
        _ => chave,
    };
}
