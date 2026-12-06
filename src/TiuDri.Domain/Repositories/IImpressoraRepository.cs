using TiuDri.Domain.Entities;

namespace TiuDri.Domain.Repositories;

public interface IImpressoraRepository
{
    Task<List<Impressora>> Listar();
    Task<Impressora?> PorId(int id);
    Task Adicionar(Impressora impressora);
    void Remover(Impressora impressora);
}
