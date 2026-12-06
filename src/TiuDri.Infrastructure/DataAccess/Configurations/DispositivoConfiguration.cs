using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TiuDri.Domain.Entities;

namespace TiuDri.Infrastructure.DataAccess.Configurations;

public class DispositivoConfiguration : IEntityTypeConfiguration<Dispositivo>
{
    public void Configure(EntityTypeBuilder<Dispositivo> b)
    {
        b.HasIndex(d => d.Token).IsUnique();
        b.Property(d => d.Nome).HasMaxLength(Dispositivo.TamanhoMaximoNome);
    }
}
