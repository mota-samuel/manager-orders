using TiuDri.Communication.Enums;

namespace TiuDri.Communication.Responses;

public record ResponseChamadoJson(int Id, int Mesa, TipoChamado Tipo, DateTime CriadoEm);
