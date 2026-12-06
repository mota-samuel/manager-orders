using Microsoft.EntityFrameworkCore;
using TiuDri.Domain.Entities;
using TiuDri.Domain.Enums;
using TiuDri.Domain.Repositories;

namespace TiuDri.Infrastructure.DataAccess.Repositories;

public class ComandaRepository(TiuDriDbContext db) : IComandaRepository
{
    private IQueryable<Comanda> Completas => db.Comandas.Include(c => c.Itens).Include(c => c.Pagamentos).Include(c => c.Parciais).AsSplitQuery();

    public Task<Comanda?> PorId(int id) => Completas.FirstOrDefaultAsync(c => c.Id == id);

    public Task<List<Comanda>> Abertas() => Completas.AsNoTracking().Where(c => c.Status == StatusComanda.Aberta).ToListAsync();

    public Task<List<Comanda>> EncerradasEntre(DateTime inicio, DateTime fim) => Completas.AsNoTracking()
        .Where(c => (c.FechadaEm >= inicio && c.FechadaEm < fim) || (c.CanceladaEm >= inicio && c.CanceladaEm < fim))
        .ToListAsync();

    public Task<int?> MaiorMesaEmUso() => db.Comandas
        .Where(c => c.Status == StatusComanda.Aberta && c.Mesa != null).MaxAsync(c => c.Mesa);

    public async Task Adicionar(Comanda comanda) => await db.Comandas.AddAsync(comanda);
}
