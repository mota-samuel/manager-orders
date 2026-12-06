using Microsoft.EntityFrameworkCore;
using TiuDri.Web.Domain;

namespace TiuDri.Web.Data;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<Dispositivo> Dispositivos => Set<Dispositivo>();
    public DbSet<Categoria> Categorias => Set<Categoria>();
    public DbSet<Produto> Produtos => Set<Produto>();
    public DbSet<Ingrediente> Ingredientes => Set<Ingrediente>();
    public DbSet<Adicional> Adicionais => Set<Adicional>();
    public DbSet<Comanda> Comandas => Set<Comanda>();
    public DbSet<ItemComanda> ItensComanda => Set<ItemComanda>();
    public DbSet<Pagamento> Pagamentos => Set<Pagamento>();
    public DbSet<Configuracao> Configuracoes => Set<Configuracao>();
    public DbSet<Impressora> Impressoras => Set<Impressora>();
    public DbSet<DestinoImpressao> DestinosImpressao => Set<DestinoImpressao>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        b.Entity<Dispositivo>().HasIndex(d => d.Token).IsUnique();

        b.Entity<Produto>().HasMany(p => p.Ingredientes).WithMany(i => i.Produtos)
            .UsingEntity(j => j.ToTable("ProdutoIngredientes"));
        b.Entity<Produto>().HasMany(p => p.Adicionais).WithMany(a => a.Produtos)
            .UsingEntity(j => j.ToTable("ProdutoAdicionais"));
        b.Entity<Produto>().HasOne(p => p.Categoria).WithMany(c => c.Produtos)
            .OnDelete(DeleteBehavior.Restrict);

        b.Entity<Comanda>().HasIndex(c => c.Status);
        b.Entity<Comanda>().Ignore(c => c.Subtotal).Ignore(c => c.Total)
            .Ignore(c => c.ItensAtivos).Ignore(c => c.Identificacao);
        b.Entity<Comanda>().HasMany(c => c.Itens).WithOne(i => i.Comanda!).HasForeignKey(i => i.ComandaId);
        b.Entity<Comanda>().HasMany(c => c.Pagamentos).WithOne().HasForeignKey(p => p.ComandaId);

        b.Entity<ItemComanda>().Ignore(i => i.Total).Ignore(i => i.PrecoUnitarioComAdicionais);
        b.Entity<ItemComanda>().OwnsMany(i => i.Adicionais, a => a.ToJson());

        b.Entity<DestinoImpressao>().HasKey(d => d.Tipo);
        b.Entity<DestinoImpressao>().HasOne(d => d.Impressora).WithMany()
            .HasForeignKey(d => d.ImpressoraId).OnDelete(DeleteBehavior.SetNull);

        // Dados iniciais: configuração padrão e uma "impressora" de teste que grava
        // os cupons em arquivos, para o sistema funcionar antes de configurar a Epson.
        b.Entity<Configuracao>().HasData(new Configuracao { Id = 1 });
        b.Entity<Impressora>().HasData(new Impressora
        {
            Id = 1, Nome = "Teste (arquivo)", Tipo = TipoImpressora.Arquivo, Destino = "impressoes", Colunas = 48,
        });
        b.Entity<DestinoImpressao>().HasData(
            Enum.GetValues<TipoDocumento>().Select(t => new DestinoImpressao { Tipo = t, ImpressoraId = 1, Copias = 1 }));
    }
}
