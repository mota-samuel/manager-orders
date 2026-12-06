using TiuDri.Domain.Entities;

namespace TiuDri.Domain.Repositories;

public interface IDispositivoRepository
{
    Task<Dispositivo?> PorToken(string token);
    Task<Dispositivo?> PorId(int id);
    Task<List<Dispositivo>> Listar();
    Task Adicionar(Dispositivo dispositivo);
    void Remover(Dispositivo dispositivo);
}
