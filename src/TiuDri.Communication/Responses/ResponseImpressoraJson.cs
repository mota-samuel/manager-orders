using TiuDri.Communication.Enums;

namespace TiuDri.Communication.Responses;

public record ResponseImpressoraJson(int Id, string Nome, TipoImpressora Tipo, string Destino, int Colunas, bool RemoverAcentos, bool CortarPapel,
    bool ModoGenerico);
