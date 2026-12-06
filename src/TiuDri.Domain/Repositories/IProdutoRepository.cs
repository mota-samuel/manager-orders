using TiuDri.Domain.Entities;

namespace TiuDri.Domain.Repositories;

public interface IProdutoRepository
{
    Task<List<Produto>> Listar();
    /// <summary>Produto com ingredientes e adicionais.</summary>
    Task<Produto?> PorId(int id);
    Task Adicionar(Produto produto);
    void Remover(Produto produto);
}
