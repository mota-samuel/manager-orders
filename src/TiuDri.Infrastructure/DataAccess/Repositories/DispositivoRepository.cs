using Microsoft.EntityFrameworkCore;
using TiuDri.Domain.Entities;
using TiuDri.Domain.Repositories;

namespace TiuDri.Infrastructure.DataAccess.Repositories;

public class DispositivoRepository(TiuDriDbContext db) : IDispositivoRepository
{
    public Task<Dispositivo?> PorToken(string token) => db.Dispositivos.AsNoTracking().FirstOrDefaultAsync(d => d.Token == token);
    public Task<Dispositivo?> PorId(int id) => db.Dispositivos.FirstOrDefaultAsync(d => d.Id == id);
    public Task<List<Dispositivo>> Listar() => db.Dispositivos.AsNoTracking().ToListAsync();
    public async Task Adicionar(Dispositivo dispositivo) => await db.Dispositivos.AddAsync(dispositivo);
    public void Remover(Dispositivo dispositivo) => db.Dispositivos.Remove(dispositivo);
}
