using Microsoft.EntityFrameworkCore;
using TiuDri.Domain.Entities;
using TiuDri.Domain.Enums;
using TiuDri.Domain.Repositories;

namespace TiuDri.Infrastructure.DataAccess.Repositories;

public class ChamadoRepository(TiuDriDbContext db) : IChamadoRepository
{
    public Task<List<Chamado>> Pendentes() =>
        db.Chamados.AsNoTracking().Where(c => c.AtendidoEm == null).OrderBy(c => c.CriadoEm).ToListAsync();

    public Task<Chamado?> PendenteDa(int mesa, TipoChamado tipo) =>
        db.Chamados.FirstOrDefaultAsync(c => c.Mesa == mesa && c.Tipo == tipo && c.AtendidoEm == null);

    public Task<Chamado?> PorId(int id) => db.Chamados.FirstOrDefaultAsync(c => c.Id == id);

    public async Task Adicionar(Chamado chamado) => await db.Chamados.AddAsync(chamado);
}
