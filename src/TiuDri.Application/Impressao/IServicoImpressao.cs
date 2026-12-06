using TiuDri.Communication.Responses;
using TiuDri.Domain.Entities;
using TiuDri.Domain.Enums;
using TiuDri.Domain.Impressao;

namespace TiuDri.Application.Impressao;

public interface IServicoImpressao
{
    /// <summary>Colunas da impressora configurada para o documento (para montar o cupom na largura certa).</summary>
    Task<int> ColunasPara(TipoDocumento tipo);
    /// <summary>Id da impressora configurada para o documento (nulo = nenhuma).</summary>
    Task<int?> ImpressoraPara(TipoDocumento tipo);
    /// <summary>Imprime na impressora configurada para o tipo de documento, com o número de cópias definido.</summary>
    Task<ResponseImpressaoJson> Imprimir(TipoDocumento tipo, Cupom cupom);
    /// <summary>Imprime numa impressora específica (teste).</summary>
    Task<ResponseImpressaoJson> ImprimirEm(Impressora impressora, Cupom cupom, string nomeDocumento);
}
