using TiuDri.Domain.Entities;
using TiuDri.Domain.Enums;
using TiuDri.Domain.Impressao;

namespace TiuDri.Domain.Services.Impressao;

/// <summary>
/// Envia um cupom para um tipo de impressora (USB/Windows, rede, arquivo...).
/// Para suportar um novo tipo basta criar outro driver: nada mais muda (aberto/fechado).
/// </summary>
public interface IDriverImpressora
{
    TipoImpressora Tipo { get; }
    Task Imprimir(Impressora impressora, Cupom cupom, string nomeDocumento);
}
