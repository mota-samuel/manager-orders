using TiuDri.Domain.Entities;
using TiuDri.Domain.Enums;
using TiuDri.Domain.Impressao;
using TiuDri.Domain.Services.Impressao;

namespace TiuDri.Infrastructure.Impressao;

/// <summary>Grava o cupom como texto numa pasta: para testar sem impressora.</summary>
public class DriverArquivo(OpcoesImpressao opcoes) : IDriverImpressora
{
    public TipoImpressora Tipo => TipoImpressora.Arquivo;

    public async Task Imprimir(Impressora impressora, Cupom cupom, string nomeDocumento)
    {
        var pasta = Path.IsPathRooted(impressora.Destino) ? impressora.Destino : Path.Combine(opcoes.PastaBase, impressora.Destino);
        Directory.CreateDirectory(pasta);
        var nome = $"{DateTime.Now:yyyyMMdd-HHmmss-fff}-{Guid.NewGuid().ToString()[..4]}.txt";
        var texto = impressora.RemoverAcentos ? Cupom.SemAcentos(cupom.ParaTexto()) : cupom.ParaTexto();
        await File.WriteAllTextAsync(Path.Combine(pasta, nome), $"[{nomeDocumento}]\n{texto}");
    }
}
