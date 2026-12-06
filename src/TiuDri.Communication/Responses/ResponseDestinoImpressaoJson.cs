using TiuDri.Communication.Enums;

namespace TiuDri.Communication.Responses;

public record ResponseDestinoImpressaoJson(TipoDocumento Tipo, string Rotulo, int? ImpressoraId, int Copias);
