using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TiuDri.Domain.Entities;

namespace TiuDri.Infrastructure.DataAccess.Configurations;

public class ComandaConfiguration : IEntityTypeConfiguration<Comanda>
{
    public void Configure(EntityTypeBuilder<Comanda> b)
    {
        b.HasIndex(c => c.Status);
        b.Ignore(c => c.ItensAtivos).Ignore(c => c.ItensPendentes).Ignore(c => c.ItensEnviados)
            .Ignore(c => c.Subtotal).Ignore(c => c.Total).Ignore(c => c.Identificacao)
            .Ignore(c => c.ItensEmAberto).Ignore(c => c.SubtotalEmAberto).Ignore(c => c.JaRecebido).Ignore(c => c.Restante)
            .Ignore(c => c.ItensDoClienteAConferir).Ignore(c => c.Local)
            .Ignore(c => c.Vazia).Ignore(c => c.UltimoEnvioEm).Ignore(c => c.ItensNaCozinha);

        b.HasMany(c => c.Itens).WithOne().HasForeignKey(i => i.ComandaId).OnDelete(DeleteBehavior.Cascade);
        b.HasMany(c => c.Pagamentos).WithOne().HasForeignKey(p => p.ComandaId).OnDelete(DeleteBehavior.Cascade);
        b.HasMany(c => c.Parciais).WithOne().HasForeignKey(p => p.ComandaId).OnDelete(DeleteBehavior.Cascade);
        b.Navigation(c => c.Itens).UsePropertyAccessMode(PropertyAccessMode.Field);
        b.Navigation(c => c.Parciais).UsePropertyAccessMode(PropertyAccessMode.Field);
        b.Navigation(c => c.Pagamentos).UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}

public class PagamentoConfiguration : IEntityTypeConfiguration<Pagamento>
{
    public void Configure(EntityTypeBuilder<Pagamento> b) => b.ToTable("Pagamentos");
}

public class ChamadoConfiguration : IEntityTypeConfiguration<Chamado>
{
    public void Configure(EntityTypeBuilder<Chamado> b)
    {
        b.Ignore(c => c.Pendente);
        b.HasIndex(c => c.AtendidoEm);
    }
}

public class RecebimentoParcialConfiguration : IEntityTypeConfiguration<RecebimentoParcial>
{
    public void Configure(EntityTypeBuilder<RecebimentoParcial> b)
    {
        b.ToTable("RecebimentosParciais");
        b.Ignore(p => p.Total);
        b.HasIndex(p => new { p.ComandaId, p.Numero }).IsUnique();
    }
}

public class ItemComandaConfiguration : IEntityTypeConfiguration<ItemComanda>
{
    public void Configure(EntityTypeBuilder<ItemComanda> b)
    {
        b.ToTable("ItensComanda");
        b.HasIndex(i => i.EnviadoEm);   // histórico do modelo de tempo de cozinha
        b.Ignore(i => i.Total).Ignore(i => i.PrecoUnitarioFinal).Ignore(i => i.ValorAdicionais).Ignore(i => i.TemTroca).Ignore(i => i.Pago).Ignore(i => i.DescontoRetirada).Ignore(i => i.NaCozinha);
        b.OwnsMany(i => i.Retirados, r => r.ToJson());
        // Adicionais cobrados ficam numa coluna JSON dentro do próprio item.
        b.OwnsMany(i => i.Adicionais, a => a.ToJson());
    }
}
