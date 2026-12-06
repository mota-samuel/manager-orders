using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TiuDri.Domain.Entities;

namespace TiuDri.Infrastructure.DataAccess.Configurations;

public class CategoriaConfiguration : IEntityTypeConfiguration<Categoria>
{
    public void Configure(EntityTypeBuilder<Categoria> b)
    {
        b.HasMany(c => c.Produtos).WithOne(p => p.Categoria).HasForeignKey(p => p.CategoriaId).OnDelete(DeleteBehavior.Restrict);
        b.Navigation(c => c.Produtos).UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}

public class ProdutoConfiguration : IEntityTypeConfiguration<Produto>
{
    public void Configure(EntityTypeBuilder<Produto> b)
    {
        b.HasMany(p => p.Ingredientes).WithMany(i => i.Produtos).UsingEntity(j => j.ToTable("ProdutoIngredientes"));
        b.HasMany(p => p.Adicionais).WithMany(a => a.Produtos).UsingEntity(j => j.ToTable("ProdutoAdicionais"));
        b.Navigation(p => p.Ingredientes).UsePropertyAccessMode(PropertyAccessMode.Field);
        b.Navigation(p => p.Adicionais).UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}

public class IngredienteConfiguration : IEntityTypeConfiguration<Ingrediente>
{
    public void Configure(EntityTypeBuilder<Ingrediente> b) =>
        b.Navigation(i => i.Produtos).UsePropertyAccessMode(PropertyAccessMode.Field);
}

public class AdicionalConfiguration : IEntityTypeConfiguration<Adicional>
{
    public void Configure(EntityTypeBuilder<Adicional> b) =>
        b.Navigation(a => a.Produtos).UsePropertyAccessMode(PropertyAccessMode.Field);
}
