using TiuDri.Domain.Entities;

namespace TiuDri.Domain.Repositories;

public interface IAdicionalRepository
{
    Task<List<Adicional>> Listar();
    Task<List<Adicional>> PorIds(IEnumerable<int> ids);
    Task<Adicional?> PorId(int id);
    Task Adicionar(Adicional adicional);
    void Remover(Adicional adicional);
}
