namespace TiuDri.Communication.Responses;

/// <param name="UltimoAcesso">Atualizado no máximo a cada poucos minutos.</param>
/// <param name="AprovadoPor">"PIN", "Computador do caixa" ou o nome de quem aprovou.</param>
public record ResponseDispositivoDetalheJson(int Id, string Nome, string? IpPrimeiroAcesso, string? UserAgent, DateTime CriadoEm, bool Ativo,
    TiuDri.Communication.Enums.NivelAcesso Nivel = TiuDri.Communication.Enums.NivelAcesso.Equipe,
    int? PessoaId = null, DateTime? UltimoAcesso = null, string? AprovadoPor = null);
