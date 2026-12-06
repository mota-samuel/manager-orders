using TiuDri.Domain.Entities;

namespace TiuDri.Domain.Repositories;

public interface IComandaRepository
{
    /// <summary>Comanda completa (itens e pagamentos).</summary>
    Task<Comanda?> PorId(int id);
    Task<List<Comanda>> Abertas();
    Task<List<Comanda>> EncerradasEntre(DateTime inicio, DateTime fim);
    Task<int?> MaiorMesaEmUso();
    Task Adicionar(Comanda comanda);
}
