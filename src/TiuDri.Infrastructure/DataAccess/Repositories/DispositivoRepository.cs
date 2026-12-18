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
    /// <summary>Aparelhos de verdade (o "Caixa" do computador do sistema não entra na lista).</summary>
    public Task<List<Dispositivo>> Listar() =>
        db.Dispositivos.AsNoTracking().Where(d => d.Token != Dispositivo.TokenComputadorDoCaixa).ToListAsync();
    public Task<List<Dispositivo>> DaPessoa(int pessoaId) => db.Dispositivos.Where(d => d.PessoaId == pessoaId).ToListAsync();
    public Task<List<Dispositivo>> Pendentes() =>
        db.Dispositivos.AsNoTracking().Where(d => d.Situacao == SituacaoAparelho.Pendente).OrderBy(d => d.PedidoEm).ToListAsync();
    public async Task Adicionar(Dispositivo dispositivo) => await db.Dispositivos.AddAsync(dispositivo);
    public void Remover(Dispositivo dispositivo) => db.Dispositivos.Remove(dispositivo);
    public async Task<Dispositivo> ComputadorDoCaixa(DateTime agora)
    {
        if (await PorToken(Dispositivo.TokenComputadorDoCaixa) is { } existente) return existente;
        // Chamado no começo da requisição (middleware): ainda não há outras alterações pendentes.
        var novo = Dispositivo.ComputadorDoCaixa(agora);
        db.Dispositivos.Add(novo);
        try { await db.SaveChangesAsync(); }
        catch (DbUpdateException)
        {
            // Duas requisições ao mesmo tempo na primeira vez: a outra já criou.
            db.Entry(novo).State = EntityState.Detached;
            return (await PorToken(Dispositivo.TokenComputadorDoCaixa))!;
        }
        db.Entry(novo).State = EntityState.Detached;
        return novo;
    }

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
