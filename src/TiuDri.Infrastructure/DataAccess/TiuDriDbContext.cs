using Microsoft.EntityFrameworkCore;
using TiuDri.Domain.Entities;

namespace TiuDri.Infrastructure.DataAccess;

public class TiuDriDbContext(DbContextOptions<TiuDriDbContext> options) : DbContext(options)
{
    public DbSet<Dispositivo> Dispositivos => Set<Dispositivo>();
    public DbSet<Pessoa> Pessoas => Set<Pessoa>();
    public DbSet<Categoria> Categorias => Set<Categoria>();
    public DbSet<Produto> Produtos => Set<Produto>();
    public DbSet<Ingrediente> Ingredientes => Set<Ingrediente>();
    public DbSet<Adicional> Adicionais => Set<Adicional>();
    public DbSet<Comanda> Comandas => Set<Comanda>();
    public DbSet<Chamado> Chamados => Set<Chamado>();
    public DbSet<Configuracao> Configuracoes => Set<Configuracao>();
    public DbSet<Impressora> Impressoras => Set<Impressora>();
    public DbSet<DestinoImpressao> DestinosImpressao => Set<DestinoImpressao>();

    protected override void OnModelCreating(ModelBuilder modelBuilder) =>
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(TiuDriDbContext).Assembly);
}
