using TiuDri.Domain.Entities;
using TiuDri.Domain.Enums;

namespace TiuDri.Domain.Repositories;

public interface IChamadoRepository
{
    Task<List<Chamado>> Pendentes();
    Task<Chamado?> PendenteDa(int mesa, TipoChamado tipo);
    Task<Chamado?> PorId(int id);
    Task Adicionar(Chamado chamado);
}
