namespace TiuDri.Communication.Responses;

public record ResponsePainelJson(int QuantidadeMesas, decimal TaxaServicoPercentual, IEnumerable<ResponseComandaResumoJson> Comandas,
    IEnumerable<ResponseChamadoJson> Chamados, bool PedidoPeloCelular, bool PixAtivo = false,
    ResponseCozinhaJson? Cozinha = null);
