using TiuDri.Communication.Enums;

namespace TiuDri.Communication.Requests;

/// <param name="Consumo">Comer aqui, levar ou retirada. Nulo: ao abrir = comer aqui; ao alterar = mantém.</param>
public record RequestAbrirComandaJson(TipoComanda Tipo, int? Mesa, string? Cliente, FormaConsumo? Consumo = null);
