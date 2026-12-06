using System.Globalization;

namespace TiuDri.Web.Domain;

public static class Moeda
{
    public static readonly CultureInfo PtBr = CultureInfo.GetCultureInfo("pt-BR");
    public static string F(decimal valor) => valor.ToString("C", PtBr);
    /// <summary>Sem o símbolo, para colunas de cupom: "1.234,50".</summary>
    public static string N(decimal valor) => valor.ToString("N2", PtBr);
}
