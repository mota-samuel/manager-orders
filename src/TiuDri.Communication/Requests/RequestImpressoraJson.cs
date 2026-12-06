using TiuDri.Communication.Enums;

namespace TiuDri.Communication.Requests;

public record RequestImpressoraJson(string? Nome, TipoImpressora Tipo, string? Destino, int Colunas, bool RemoverAcentos, bool CortarPapel,
    bool ModoGenerico = false);
