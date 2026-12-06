using TiuDri.Domain.Entities;

namespace TiuDri.Domain.Repositories;

public interface ICategoriaRepository
{
    /// <summary>Categorias com seus produtos (para contagem).</summary>
    Task<List<Categoria>> Listar();
    /// <summary>Categorias ativas com os produtos ativos, ingredientes e adicionais: o cardápio de pedidos.</summary>
    Task<List<Categoria>> ListarCardapio();
    Task<Categoria?> PorId(int id);
    Task<bool> Existe(int id);
    Task<bool> PossuiProdutos(int id);
    Task Adicionar(Categoria categoria);
    void Remover(Categoria categoria);
}
