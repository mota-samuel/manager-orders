using TiuDri.Domain.Entities;

namespace TiuDri.Domain.Repositories;

public interface IPessoaRepository
{
    Task<List<Pessoa>> Listar();
    Task<Pessoa?> PorId(int id);
    Task Adicionar(Pessoa pessoa);
    void Remover(Pessoa pessoa);
}
