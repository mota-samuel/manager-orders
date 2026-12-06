using System.Globalization;

namespace TiuDri.Domain.Comum;

public static class Moeda
{
    public static readonly CultureInfo PtBr = CultureInfo.GetCultureInfo("pt-BR");
    /// <summary>"R$ 1.234,50"</summary>
    public static string F(decimal valor) => valor.ToString("C", PtBr);
    /// <summary>"1.234,50" (sem símbolo, para colunas de cupom).</summary>
    public static string N(decimal valor) => valor.ToString("N2", PtBr);
}
