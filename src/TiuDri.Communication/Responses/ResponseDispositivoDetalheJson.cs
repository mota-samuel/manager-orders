namespace TiuDri.Communication.Responses;

public record ResponseDispositivoDetalheJson(int Id, string Nome, string? IpPrimeiroAcesso, string? UserAgent, DateTime CriadoEm, bool Ativo,
    TiuDri.Communication.Enums.NivelAcesso Nivel = TiuDri.Communication.Enums.NivelAcesso.Equipe);
