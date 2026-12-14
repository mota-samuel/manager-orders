using System.Text;
using TiuDri.Domain.Entities;
using TiuDri.Domain.Impressao;

namespace TiuDri.Infrastructure.Impressao;

/// <summary>
/// Converte um <see cref="Cupom"/> em comandos ESC/POS (padrão Epson, TM-T20X).
/// Usa a página de código PC860 (Português) para imprimir acentos.
/// Também serve para as térmicas genéricas de 58 mm (JP-58H, POS-58...), que seguem o mesmo padrão.
/// </summary>
public static class EscPos
{
    private const byte Esc = 0x1B, Gs = 0x1D, Fs = 0x1C, Lf = 0x0A;
    private const byte PaginaPc860 = 3;

    static EscPos() => Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);

    public static byte[] Gerar(Cupom cupom, Impressora impressora) =>
        Gerar(cupom, impressora.RemoverAcentos, impressora.CortarPapel, impressora.ModoGenerico);

    public static byte[] Gerar(Cupom cupom, bool removerAcentos, bool cortar, bool modoGenerico = false)
    {
        var enc = Encoding.GetEncoding(860);
        using var ms = new MemoryStream();
        void W(params byte[] b) => ms.Write(b);

        W(Esc, (byte)'@');                // inicializa
        if (modoGenerico)
            W(Fs, (byte)'.');             // desliga o modo chinês das impressoras genéricas
        W(Esc, (byte)'t', PaginaPc860);   // tabela de caracteres

        foreach (var l in cupom.Linhas)
        {
            if (l.QrCode is not null)
            {
                W(Gs, (byte)'!', 0);
                W(QrCodeComoImagem(l.QrCode, cupom.Colunas));
                continue;
            }
            W(Esc, (byte)'a', l.Alinhamento switch { Alinhamento.Centro => 1, Alinhamento.Direita => 2, _ => 0 });
            W(Esc, (byte)'E', l.Negrito ? (byte)1 : (byte)0);
            W(Gs, (byte)'!', l.Tamanho switch { Tamanho.Alto => 0x01, Tamanho.Grande => 0x11, _ => 0x00 });
            var texto = removerAcentos ? Cupom.SemAcentos(l.Texto) : l.Texto;
            W(enc.GetBytes(texto));
            W(Lf);
        }

        W(Gs, (byte)'!', 0);
        W(Esc, (byte)'E', 0);
        W(Esc, (byte)'a', 0);
        if (cortar)
            W(Gs, (byte)'V', 66, 3);      // avança o papel e faz corte parcial
        else
            W(Esc, (byte)'d', 5);         // só avança 5 linhas
        return ms.ToArray();
    }

    /// <summary>
    /// QR Code como imagem (GS v 0). Funciona na Epson e nas genéricas de 58 mm, que nem sempre têm o
    /// comando de QR Code próprio. A imagem já vem centralizada na largura do papel.
    /// </summary>
    public static byte[] QrCodeComoImagem(string conteudo, int colunas)
    {
        // Fonte normal = 12 pontos por caractere: 48 colunas = 576 pontos (80 mm), 32 colunas = 384 (58 mm).
        var pontos = Math.Clamp(colunas * 12, 256, 576) / 8 * 8;
        using var dados = QRCoder.QRCodeGenerator.GenerateQrCode(conteudo, QRCoder.QRCodeGenerator.ECCLevel.M);
        var matriz = dados.ModuleMatrix;   // já inclui a margem branca em volta
        var modulos = matriz.Count;
        var escala = Math.Clamp(pontos * 7 / 10 / modulos, 2, 8);
        var lado = modulos * escala;
        var esquerda = (pontos - lado) / 2;
        var bytesPorLinha = pontos / 8;

        using var ms = new MemoryStream();
        ms.Write([Esc, (byte)'a', 0]);
        // Em faixas de até 96 linhas: algumas impressoras genéricas não aceitam imagem alta de uma vez.
        for (var inicio = 0; inicio < lado; inicio += 96)
        {
            var altura = Math.Min(96, lado - inicio);
            ms.Write([Gs, (byte)'v', (byte)'0', 0, (byte)(bytesPorLinha % 256), (byte)(bytesPorLinha / 256), (byte)(altura % 256), (byte)(altura / 256)]);
            var linha = new byte[bytesPorLinha];
            for (var y = inicio; y < inicio + altura; y++)
            {
                Array.Clear(linha);
                var linhaQr = matriz[y / escala];
                for (var x = 0; x < lado; x++)
                {
                    if (!linhaQr[x / escala]) continue;
                    var px = esquerda + x;
                    linha[px / 8] |= (byte)(0x80 >> (px % 8));
                }
                ms.Write(linha);
            }
        }
        ms.Write([Lf]);
        return ms.ToArray();
    }
}
