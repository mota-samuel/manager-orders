using Microsoft.EntityFrameworkCore;
using TiuDri.Domain.Entities;
using TiuDri.Domain.Enums;
using TiuDri.Domain.Repositories;

namespace TiuDri.Infrastructure.DataAccess.Repositories;

public class DispositivoRepository(TiuDriDbContext db) : IDispositivoRepository
{
    public Task<Dispositivo?> PorToken(string token) => db.Dispositivos.AsNoTracking().FirstOrDefaultAsync(d => d.Token == token);
    public Task<Dispositivo?> PorTokenParaAlterar(string token) => db.Dispositivos.FirstOrDefaultAsync(d => d.Token == token);
    public Task<Dispositivo?> PorId(int id) => db.Dispositivos.FirstOrDefaultAsync(d => d.Id == id);
    public Task<List<Dispositivo>> Listar() => db.Dispositivos.AsNoTracking().ToListAsync();
    public Task<List<Dispositivo>> DaPessoa(int pessoaId) => db.Dispositivos.Where(d => d.PessoaId == pessoaId).ToListAsync();
    public Task<List<Dispositivo>> Pendentes() =>
        db.Dispositivos.AsNoTracking().Where(d => d.Situacao == SituacaoAparelho.Pendente).OrderBy(d => d.PedidoEm).ToListAsync();
    public async Task Adicionar(Dispositivo dispositivo) => await db.Dispositivos.AddAsync(dispositivo);
    public void Remover(Dispositivo dispositivo) => db.Dispositivos.Remove(dispositivo);
    public Task MarcarAcesso(int id, DateTime agora) =>
        db.Dispositivos.Where(d => d.Id == id).ExecuteUpdateAsync(s => s.SetProperty(d => d.UltimoAcesso, agora));
}

public class PessoaRepository(TiuDriDbContext db) : IPessoaRepository
{
    public Task<List<Pessoa>> Listar() => db.Pessoas.AsNoTracking().OrderBy(p => p.Nome).ToListAsync();
    public Task<Pessoa?> PorId(int id) => db.Pessoas.FirstOrDefaultAsync(p => p.Id == id);
    public async Task Adicionar(Pessoa pessoa) => await db.Pessoas.AddAsync(pessoa);
    public void Remover(Pessoa pessoa) => db.Pessoas.Remove(pessoa);
}
