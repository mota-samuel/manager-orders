using TiuDri.Communication.Enums;

namespace TiuDri.Communication.Responses;

/// <summary>O que o cliente vê no celular: cardápio, a conta da mesa e os chamados em aberto.</summary>
public record ResponseMesaClienteJson(string NomeLoja, string? Slogan, int Mesa, IEnumerable<ResponseCategoriaCardapioJson> Cardapio,
    ResponseContaClienteJson Conta, IEnumerable<TipoChamado> Chamados);
