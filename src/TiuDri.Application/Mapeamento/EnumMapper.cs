using Com = TiuDri.Communication.Enums;
using Dom = TiuDri.Domain.Enums;

namespace TiuDri.Application.Mapeamento;

/// <summary>
/// Converte os enums da comunicação (JSON) para os do domínio e vice-versa.
/// Os dois lados têm os mesmos nomes e valores (garantido por teste), então a conversão é direta.
/// </summary>
public static class EnumMapper
{
    public static Dom.TipoComanda ParaDominio(this Com.TipoComanda v) => (Dom.TipoComanda)v;
    public static Dom.FormaPagamento ParaDominio(this Com.FormaPagamento v) => (Dom.FormaPagamento)v;
    public static Dom.TipoChamado ParaDominio(this Com.TipoChamado v) => (Dom.TipoChamado)v;
    public static Dom.TipoImpressora ParaDominio(this Com.TipoImpressora v) => (Dom.TipoImpressora)v;
    public static Dom.TipoDocumento ParaDominio(this Com.TipoDocumento v) => (Dom.TipoDocumento)v;
    public static Dom.FormaConsumo ParaDominio(this Com.FormaConsumo v) => (Dom.FormaConsumo)v;
    public static Dom.NivelAcesso? ParaDominio(this Com.NivelAcesso? v) => (Dom.NivelAcesso?)v;
    public static Dom.NivelAcesso ParaDominio(this Com.NivelAcesso v) => (Dom.NivelAcesso)v;
    public static Dom.TipoChavePix ParaDominio(this Com.TipoChavePix v) => (Dom.TipoChavePix)v;
    public static Dom.FormaConsumo? ParaDominio(this Com.FormaConsumo? v) => (Dom.FormaConsumo?)v;

    public static Com.TipoComanda ParaComunicacao(this Dom.TipoComanda v) => (Com.TipoComanda)v;
    public static Com.StatusComanda ParaComunicacao(this Dom.StatusComanda v) => (Com.StatusComanda)v;
    public static Com.StatusItem ParaComunicacao(this Dom.StatusItem v) => (Com.StatusItem)v;
    public static Com.FormaPagamento ParaComunicacao(this Dom.FormaPagamento v) => (Com.FormaPagamento)v;
    public static Com.TipoChamado ParaComunicacao(this Dom.TipoChamado v) => (Com.TipoChamado)v;
    public static Com.TipoImpressora ParaComunicacao(this Dom.TipoImpressora v) => (Com.TipoImpressora)v;
    public static Com.TipoDocumento ParaComunicacao(this Dom.TipoDocumento v) => (Com.TipoDocumento)v;
    public static Com.FormaConsumo ParaComunicacao(this Dom.FormaConsumo v) => (Com.FormaConsumo)v;
    public static Com.NivelAcesso ParaComunicacao(this Dom.NivelAcesso v) => (Com.NivelAcesso)v;
    public static Com.TipoChavePix ParaComunicacao(this Dom.TipoChavePix v) => (Com.TipoChavePix)v;
}
