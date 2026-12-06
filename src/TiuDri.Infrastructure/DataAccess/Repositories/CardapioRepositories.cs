using Microsoft.EntityFrameworkCore;
using TiuDri.Domain.Entities;
using TiuDri.Domain.Repositories;

namespace TiuDri.Infrastructure.DataAccess.Repositories;

public class CategoriaRepository(TiuDriDbContext db) : ICategoriaRepository
{
    public Task<List<Categoria>> Listar() => db.Categorias.AsNoTracking().Include(c => c.Produtos).ToListAsync();

    public Task<List<Categoria>> ListarCardapio() => db.Categorias.AsNoTracking()
        .Where(c => c.Ativo)
        .Include(c => c.Produtos.Where(p => p.Ativo)).ThenInclude(p => p.Ingredientes).ThenInclude(pi => pi.Ingrediente)
        .Include(c => c.Produtos.Where(p => p.Ativo)).ThenInclude(p => p.Adicionais)
        .AsSplitQuery().ToListAsync();

    public Task<Categoria?> PorId(int id) => db.Categorias.FirstOrDefaultAsync(c => c.Id == id);
    public Task<bool> Existe(int id) => db.Categorias.AnyAsync(c => c.Id == id);
    public Task<bool> PossuiProdutos(int id) => db.Produtos.AnyAsync(p => p.CategoriaId == id);
    public async Task Adicionar(Categoria categoria) => await db.Categorias.AddAsync(categoria);
    public void Remover(Categoria categoria) => db.Categorias.Remove(categoria);
}

public class ProdutoRepository(TiuDriDbContext db) : IProdutoRepository
{
    public Task<List<Produto>> Listar() => db.Produtos.AsNoTracking()
        .Include(p => p.Categoria).Include(p => p.Ingredientes).ThenInclude(pi => pi.Ingrediente).Include(p => p.Adicionais)
        .AsSplitQuery().ToListAsync();

    public Task<Produto?> PorId(int id) => db.Produtos
        .Include(p => p.Categoria).Include(p => p.Ingredientes).ThenInclude(pi => pi.Ingrediente).Include(p => p.Adicionais)
        .AsSplitQuery().FirstOrDefaultAsync(p => p.Id == id);

    public async Task Adicionar(Produto produto) => await db.Produtos.AddAsync(produto);
    public void Remover(Produto produto) => db.Produtos.Remove(produto);
}

public class IngredienteRepository(TiuDriDbContext db) : IIngredienteRepository
{
    public Task<List<Ingrediente>> Listar() => db.Ingredientes.AsNoTracking().Include(i => i.Produtos).ToListAsync();
    public Task<List<Ingrediente>> PorIds(IEnumerable<int> ids) => db.Ingredientes.Where(i => ids.Contains(i.Id)).ToListAsync();
    public Task<Ingrediente?> PorId(int id) => db.Ingredientes.FirstOrDefaultAsync(i => i.Id == id);
    public async Task Adicionar(Ingrediente ingrediente) => await db.Ingredientes.AddAsync(ingrediente);
    public void Remover(Ingrediente ingrediente) => db.Ingredientes.Remove(ingrediente);
}

public class AdicionalRepository(TiuDriDbContext db) : IAdicionalRepository
{
    public Task<List<Adicional>> Listar() => db.Adicionais.AsNoTracking().Include(a => a.Produtos).ToListAsync();
    public Task<List<Adicional>> PorIds(IEnumerable<int> ids) => db.Adicionais.Where(a => ids.Contains(a.Id)).ToListAsync();
    public Task<Adicional?> PorId(int id) => db.Adicionais.FirstOrDefaultAsync(a => a.Id == id);
    public async Task Adicionar(Adicional adicional) => await db.Adicionais.AddAsync(adicional);
    public void Remover(Adicional adicional) => db.Adicionais.Remove(adicional);
}
