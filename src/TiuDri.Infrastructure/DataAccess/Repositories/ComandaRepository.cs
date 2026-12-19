using TiuDri.Domain.Services.Cozinha;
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

    public Task<List<Comanda>> ComEnviosDesde(DateTime desde) => Completas.AsNoTracking()
        .Where(c => c.Status != StatusComanda.Cancelada && c.Itens.Any(i => i.EnviadoEm >= desde))
        .ToListAsync();

    public Task<List<ItemEnviado>> LanchesEnviadosDesde(DateTime desde) => db.Set<ItemComanda>().AsNoTracking()
        .Where(i => i.Status == StatusItem.Enviado && !i.Bebida && i.EnviadoEm >= desde
            && db.Comandas.Any(c => c.Id == i.ComandaId && c.Status != StatusComanda.Cancelada))
        .Select(i => new ItemEnviado(i.ComandaId, i.EnviadoEm!.Value, i.ProntoEm, i.Quantidade))
        .ToListAsync();

    public Task<int?> MaiorMesaEmUso() => db.Comandas
        .Where(c => c.Status == StatusComanda.Aberta && c.Mesa != null).MaxAsync(c => c.Mesa);

    public Task<Comanda?> AbertaDaMesa(int mesa) => Completas
        .Where(c => c.Status == StatusComanda.Aberta && c.Tipo == TipoComanda.Mesa && c.Mesa == mesa)
        .OrderBy(c => c.AbertaEm).FirstOrDefaultAsync();

    public void Remover(Comanda comanda) => db.Comandas.Remove(comanda);

    public async Task Adicionar(Comanda comanda) => await db.Comandas.AddAsync(comanda);
}
