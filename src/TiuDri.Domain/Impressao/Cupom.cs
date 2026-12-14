using System.Globalization;
using System.Text;

namespace TiuDri.Domain.Impressao;

public enum Alinhamento { Esquerda, Centro, Direita }

/// <summary>Normal; Alto = altura dupla; Grande = altura e largura duplas (metade das colunas).</summary>
public enum Tamanho { Normal, Alto, Grande }

/// <param name="QrCode">Quando preenchido, a linha é um QR Code com este conteúdo (o texto fica vazio).</param>
public record LinhaCupom(string Texto, Alinhamento Alinhamento, Tamanho Tamanho, bool Negrito, string? QrCode = null);

/// <summary>
/// Monta um cupom independente da impressora. Quebra as linhas conforme a largura
/// e depois é convertido para ESC/POS (impressora) ou texto puro (arquivo/teste).
/// </summary>
public class Cupom(int colunas = 48)
{
    public int Colunas { get; } = colunas;
    public List<LinhaCupom> Linhas { get; } = new();

    public Cupom Texto(string texto, Alinhamento al = Alinhamento.Esquerda, Tamanho tam = Tamanho.Normal,
        bool negrito = false, int recuo = 0)
    {
        var largura = (tam == Tamanho.Grande ? Colunas / 2 : Colunas) - recuo;
        foreach (var parte in Quebrar(texto, largura))
            Linhas.Add(new LinhaCupom(new string(' ', recuo) + parte, al, tam, negrito));
        return this;
    }

    public Cupom Centro(string texto, Tamanho tam = Tamanho.Normal, bool negrito = false)
        => Texto(texto, Alinhamento.Centro, tam, negrito);

    public Cupom Separador(char c = '-') { Linhas.Add(new(new string(c, Colunas), Alinhamento.Esquerda, Tamanho.Normal, false)); return this; }

    /// <summary>QR Code centralizado (a impressora recebe como imagem).</summary>
    public Cupom QrCode(string conteudo) { Linhas.Add(new("", Alinhamento.Centro, Tamanho.Normal, false, conteudo)); return this; }

    public Cupom Vazia() { Linhas.Add(new("", Alinhamento.Esquerda, Tamanho.Normal, false)); return this; }

    /// <summary>Texto à esquerda e valor alinhado à direita na mesma linha.</summary>
    public Cupom Colunado(string esquerda, string direita, bool negrito = false, Tamanho tam = Tamanho.Normal)
    {
        var largura = tam == Tamanho.Grande ? Colunas / 2 : Colunas;
        var espacoEsq = largura - direita.Length - 1;
        var partes = Quebrar(esquerda, espacoEsq).ToList();
        for (var i = 0; i < partes.Count - 1; i++)
            Linhas.Add(new(partes[i], Alinhamento.Esquerda, tam, negrito));
        var ultima = partes.Count > 0 ? partes[^1] : "";
        Linhas.Add(new(ultima.PadRight(largura - direita.Length) + direita, Alinhamento.Esquerda, tam, negrito));
        return this;
    }

    public static IEnumerable<string> Quebrar(string texto, int largura)
    {
        if (largura < 1) largura = 1;
        foreach (var paragrafo in (texto ?? "").Replace("\r", "").Split('\n'))
        {
            if (paragrafo.Length == 0) { yield return ""; continue; }
            var linha = new StringBuilder();
            foreach (var palavra in paragrafo.Split(' ', StringSplitOptions.RemoveEmptyEntries))
            {
                var p = palavra;
                if (linha.Length > 0 && linha.Length + 1 + p.Length > largura)
                {
                    yield return linha.ToString();
                    linha.Clear();
                }
                while (p.Length > largura)
                {
                    if (linha.Length > 0) { yield return linha.ToString(); linha.Clear(); }
                    yield return p[..largura];
                    p = p[largura..];
                }
                if (linha.Length > 0) linha.Append(' ');
                linha.Append(p);
            }
            yield return linha.ToString();
        }
    }

    public string ParaTexto()
    {
        var sb = new StringBuilder();
        foreach (var l in Linhas)
        {
            if (l.QrCode is not null) { sb.AppendLine($"[QR CODE: {l.QrCode}]"); continue; }
            var largura = l.Tamanho == Tamanho.Grande ? Colunas / 2 : Colunas;
            var t = l.Alinhamento switch
            {
                Alinhamento.Centro => l.Texto.PadLeft((largura + l.Texto.Length) / 2),
                Alinhamento.Direita => l.Texto.PadLeft(largura),
                _ => l.Texto,
            };
            if (l.Tamanho == Tamanho.Grande) t = string.Join(" ", t.ToCharArray()); // simula letra larga
            sb.AppendLine(t.TrimEnd());
        }
        return sb.ToString();
    }

    public static string SemAcentos(string s)
    {
        var normalizado = s.Normalize(NormalizationForm.FormD);
        var sb = new StringBuilder(normalizado.Length);
        foreach (var c in normalizado)
            if (CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark) sb.Append(c);
        return sb.ToString().Normalize(NormalizationForm.FormC);
    }
}
