using TiuDri.Communication.Enums;

namespace TiuDri.Communication.Requests;

public record RequestDestinoImpressaoJson(TipoDocumento Tipo, int? ImpressoraId, int Copias);
