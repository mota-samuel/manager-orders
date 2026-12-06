using TiuDri.Domain.Entities;

namespace TiuDri.Domain.Repositories;

public interface IIngredienteRepository
{
    Task<List<Ingrediente>> Listar();
    Task<List<Ingrediente>> PorIds(IEnumerable<int> ids);
    Task<Ingrediente?> PorId(int id);
    Task Adicionar(Ingrediente ingrediente);
    void Remover(Ingrediente ingrediente);
}
