using Com = TiuDri.Communication.Enums;
using Dom = TiuDri.Domain.Enums;

namespace TiuDri.UnitTests.Communication;

/// <summary>
/// Os enums da comunicação (JSON) espelham os do domínio. Se alguém mudar um lado e esquecer o outro,
/// este teste falha (a conversão em EnumMapper depende de nomes e valores iguais).
/// </summary>
public class EnumsTests
{
    public static TheoryData<Type, Type> Pares => new()
    {
        { typeof(Com.TipoComanda), typeof(Dom.TipoComanda) },
        { typeof(Com.StatusComanda), typeof(Dom.StatusComanda) },
        { typeof(Com.StatusItem), typeof(Dom.StatusItem) },
        { typeof(Com.FormaPagamento), typeof(Dom.FormaPagamento) },
        { typeof(Com.TipoImpressora), typeof(Dom.TipoImpressora) },
        { typeof(Com.TipoDocumento), typeof(Dom.TipoDocumento) },
        { typeof(Com.FormaConsumo), typeof(Dom.FormaConsumo) },
        { typeof(Com.NivelAcesso), typeof(Dom.NivelAcesso) },
        { typeof(Com.TipoChavePix), typeof(Dom.TipoChavePix) },
    };

    [Theory]
    [MemberData(nameof(Pares))]
    public void Enum_da_comunicacao_igual_ao_do_dominio(Type comunicacao, Type dominio)
    {
        static IEnumerable<(string, int)> Itens(Type t) =>
            Enum.GetValues(t).Cast<object>().Select(v => (Enum.GetName(t, v)!, Convert.ToInt32(v)));
        Assert.Equal(Itens(dominio), Itens(comunicacao));
    }
}
