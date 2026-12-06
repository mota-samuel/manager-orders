using Microsoft.EntityFrameworkCore;
using TiuDri.Domain.Entities;
using TiuDri.Domain.Enums;
using TiuDri.Domain.Repositories;

namespace TiuDri.Infrastructure.DataAccess.Repositories;

public class ConfiguracaoRepository(TiuDriDbContext db) : IConfiguracaoRepository
{
    public async Task<Configuracao> Obter()
    {
        var cfg = await db.Configuracoes.FirstOrDefaultAsync();
        if (cfg is null)
        {
            cfg = Configuracao.Padrao();
            await db.Configuracoes.AddAsync(cfg);
        }
        return cfg;
    }
}

public class ImpressoraRepository(TiuDriDbContext db) : IImpressoraRepository
{
    public Task<List<Impressora>> Listar() => db.Impressoras.AsNoTracking().ToListAsync();
    public Task<Impressora?> PorId(int id) => db.Impressoras.FirstOrDefaultAsync(i => i.Id == id);
    public async Task Adicionar(Impressora impressora) => await db.Impressoras.AddAsync(impressora);
    public void Remover(Impressora impressora) => db.Impressoras.Remove(impressora);
}

public class DestinoImpressaoRepository(TiuDriDbContext db) : IDestinoImpressaoRepository
{
    public Task<List<DestinoImpressao>> Listar() => db.DestinosImpressao.AsNoTracking().ToListAsync();
    public Task<DestinoImpressao?> PorTipo(TipoDocumento tipo) =>
        db.DestinosImpressao.Include(d => d.Impressora).FirstOrDefaultAsync(d => d.Tipo == tipo);
    public async Task Adicionar(DestinoImpressao destino) => await db.DestinosImpressao.AddAsync(destino);
}
