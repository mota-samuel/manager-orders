using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TiuDri.Domain.Entities;
using TiuDri.Domain.Enums;

namespace TiuDri.Infrastructure.DataAccess.Configurations;

public class ConfiguracaoConfiguration : IEntityTypeConfiguration<Configuracao>
{
    public void Configure(EntityTypeBuilder<Configuracao> b)
    {
        b.Ignore(c => c.PixAtivo).Ignore(c => c.PixChaveParaExibir);
        b.HasData(Configuracao.Padrao());
    }
}

public class ImpressoraConfiguration : IEntityTypeConfiguration<Impressora>
{
    public const int IdImpressoraTeste = 1;

    // Já vem uma impressora de teste (grava cupons em arquivo) para o sistema funcionar antes de configurar a Epson.
    public void Configure(EntityTypeBuilder<Impressora> b) =>
        b.HasData(Impressora.DeTeste(IdImpressoraTeste));
}

public class DestinoImpressaoConfiguration : IEntityTypeConfiguration<DestinoImpressao>
{
    public void Configure(EntityTypeBuilder<DestinoImpressao> b)
    {
        b.HasKey(d => d.Tipo);
        b.HasOne(d => d.Impressora).WithMany().HasForeignKey(d => d.ImpressoraId).OnDelete(DeleteBehavior.SetNull);
        b.HasData(Enum.GetValues<TipoDocumento>()
            .Select(t => new DestinoImpressao(t, ImpressoraConfiguration.IdImpressoraTeste)));
    }
}
