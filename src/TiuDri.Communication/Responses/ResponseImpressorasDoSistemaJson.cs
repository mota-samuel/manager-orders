namespace TiuDri.Communication.Responses;

public record ResponseImpressorasDoSistemaJson(bool Windows, IReadOnlyList<string> Impressoras, IReadOnlyList<string> PortasSerie);
