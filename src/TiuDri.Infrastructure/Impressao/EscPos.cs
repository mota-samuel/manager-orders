using System.Text;
using TiuDri.Domain.Impressao;

namespace TiuDri.Infrastructure.Impressao;

/// <summary>
/// Converte um <see cref="Cupom"/> em comandos ESC/POS (padrão Epson, TM-T20X).
/// Usa a página de código PC860 (Português) para imprimir acentos.
/// </summary>
public static class EscPos
{
    private const byte Esc = 0x1B, Gs = 0x1D, Lf = 0x0A;
    private const byte PaginaPc860 = 3;

    static EscPos() => Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);

    public static byte[] Gerar(Cupom cupom, bool removerAcentos, bool cortar)
    {
        var enc = Encoding.GetEncoding(860);
        using var ms = new MemoryStream();
        void W(params byte[] b) => ms.Write(b);

        W(Esc, (byte)'@');                // inicializa
        W(Esc, (byte)'t', PaginaPc860);   // tabela de caracteres

        foreach (var l in cupom.Linhas)
        {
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
}
