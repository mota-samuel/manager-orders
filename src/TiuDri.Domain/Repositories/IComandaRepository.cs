using TiuDri.Domain.Entities;

namespace TiuDri.Domain.Repositories;

public interface IComandaRepository
{
    /// <summary>Comanda completa (itens e pagamentos).</summary>
    Task<Comanda?> PorId(int id);
    Task<List<Comanda>> Abertas();
    Task<List<Comanda>> EncerradasEntre(DateTime inicio, DateTime fim);
    Task<int?> MaiorMesaEmUso();
    /// <summary>Comanda aberta mais antiga da mesa (onde entram os pedidos do QR Code).</summary>
    Task<Comanda?> AbertaDaMesa(int mesa);
    Task Adicionar(Comanda comanda);
    void Remover(Comanda comanda);
}
