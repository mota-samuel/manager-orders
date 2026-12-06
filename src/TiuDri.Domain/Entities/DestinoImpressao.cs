using TiuDri.Domain.Enums;
using TiuDri.Exception;
using TiuDri.Exception.ExceptionBase;

namespace TiuDri.Domain.Entities;

/// <summary>Para qual impressora vai cada tipo de documento, e quantas cópias.</summary>
public class DestinoImpressao
{
    public TipoDocumento Tipo { get; private set; }
    public int? ImpressoraId { get; private set; }
    public Impressora? Impressora { get; private set; }
    public int Copias { get; private set; } = 1;

    private DestinoImpressao() { }

    public DestinoImpressao(TipoDocumento tipo, int? impressoraId, int copias = 1)
    {
        Tipo = tipo;
        Definir(impressoraId, copias);
    }

    public void Definir(int? impressoraId, int copias)
    {
        if (copias is < 1 or > 5) throw new RegraDeNegocioException(MensagensDeErro.COPIAS_INVALIDAS);
        ImpressoraId = impressoraId;
        Copias = copias;
    }
}
