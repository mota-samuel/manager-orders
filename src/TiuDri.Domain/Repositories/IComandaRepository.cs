using TiuDri.Domain.Entities;

namespace TiuDri.Domain.Repositories;

public interface IComandaRepository
{
    /// <summary>Comanda completa (itens e pagamentos).</summary>
    Task<Comanda?> PorId(int id);
    Task<List<Comanda>> Abertas();
    Task<List<Comanda>> EncerradasEntre(DateTime inicio, DateTime fim);
    Task<int?> MaiorMesaEmUso();
    /// <summary>Comandas não canceladas com algum item enviado para a cozinha desde <paramref name="desde"/> (tempo de cozinha).</summary>
    Task<List<Comanda>> ComEnviosDesde(DateTime desde);
    /// <summary>Lanches (não bebidas) enviados desde <paramref name="desde"/> em comandas não canceladas: histórico do modelo de tempo.</summary>
    Task<List<TiuDri.Domain.Services.Cozinha.ItemEnviado>> LanchesEnviadosDesde(DateTime desde);
    /// <summary>Comanda aberta mais antiga da mesa (onde entram os pedidos do QR Code).</summary>
    Task<Comanda?> AbertaDaMesa(int mesa);
    Task Adicionar(Comanda comanda);
    void Remover(Comanda comanda);
}
