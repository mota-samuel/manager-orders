using TiuDri.Domain.Entities;
using TiuDri.Domain.Enums;

namespace TiuDri.Domain.Repositories;

public interface IDestinoImpressaoRepository
{
    Task<List<DestinoImpressao>> Listar();
    /// <summary>Destino com a impressora carregada.</summary>
    Task<DestinoImpressao?> PorTipo(TipoDocumento tipo);
    Task Adicionar(DestinoImpressao destino);
}
