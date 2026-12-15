using TiuDri.Communication.Responses;
using TiuDri.Domain.Entities;

namespace TiuDri.Application.Impressao;

/// <summary>Imprime os documentos de uma comanda (monta o cupom certo e manda para o destino certo).</summary>
public interface IImpressorDeComanda
{
    Task<ResponseImpressaoJson> Pedido(Comanda comanda, IEnumerable<ItemComanda> itens, bool reimpressao = false);
    Task<ResponseImpressaoJson> Alteracao(Comanda comanda, ItemComanda antes, ItemComanda depois);
    Task<ResponseImpressaoJson> Cancelamento(Comanda comanda, IEnumerable<ItemComanda> itens, string? motivo = null);
    Task<ResponseImpressaoJson> PreConta(Comanda comanda, int? pessoas = null);
    /// <summary>Avisa cozinha (se há itens em preparo) e balcão que a comanda mudou de lugar.</summary>
    Task<ResponseImpressaoJson> TrocaDeMesa(Comanda comanda, MudancaDeLocal mudanca);
    Task<ResponseImpressaoJson> ComprovanteParcial(Comanda comanda, RecebimentoParcial parcial);
    Task<ResponseImpressaoJson> Comprovante(Comanda comanda, bool reimpressao = false);
    /// <summary>A conta e o QR Code do Pix com o valor num cupom só, na impressora do comprovante.</summary>
    Task<ResponseImpressaoJson> CobrancaPix(Comanda comanda, decimal valor, IEnumerable<ItemComanda> itens, decimal taxa, decimal desconto);
}
