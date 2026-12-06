using TiuDri.Communication.Enums;

namespace TiuDri.Communication.Requests;

public record RequestAbrirComandaJson(TipoComanda Tipo, int? Mesa, string? Cliente);
