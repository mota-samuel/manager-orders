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
        b.Property(d => d.AprovadoPor).HasMaxLength(Dispositivo.TamanhoMaximoNome);
        // Remover a pessoa remove os aparelhos dela (ninguém fica entrando com um nome que não existe mais).
        b.HasOne(d => d.Pessoa).WithMany().HasForeignKey(d => d.PessoaId).OnDelete(DeleteBehavior.Cascade);
    }
}

public class PessoaConfiguration : IEntityTypeConfiguration<Pessoa>
{
    public void Configure(EntityTypeBuilder<Pessoa> b)
    {
        b.Property(p => p.Nome).HasMaxLength(Pessoa.TamanhoMaximoNome);
        b.Property(p => p.Telefone).HasMaxLength(11);
        b.Property(p => p.PinHash).HasMaxLength(64);
        b.Property(p => p.PinSalt).HasMaxLength(32);
        b.Ignore(p => p.TemPin);
        b.Ignore(p => p.TentativasRestantes);
    }
}
