namespace TiuDri.Domain.Enums;

/// <summary>
/// Onde o cliente vai consumir: comer aqui, levar (espera e leva embalado) ou retirada (pedido feito antes,
/// o cliente vem buscar depois). Vale para a comanda inteira e um item pode ser diferente.
/// </summary>
public enum FormaConsumo { Aqui = 0, Levar = 1, Retirada = 2 }
