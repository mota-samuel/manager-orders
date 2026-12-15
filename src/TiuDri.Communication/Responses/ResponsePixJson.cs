using TiuDri.Communication.Enums;

namespace TiuDri.Communication.Responses;

/// <summary>Pix configurado (tela de Config.).</summary>
public record ResponsePixConfigJson(bool Ativo, TipoChavePix? Tipo, string? Chave, string? ChaveParaExibir, string? Nome, string? Cidade);

/// <summary>Cobrança Pix com valor: o texto "copia e cola" e o QR Code (SVG) para mostrar na tela.</summary>
public record ResponsePixCobrancaJson(decimal Valor, string CopiaECola, string Svg, string ChaveParaExibir, string Nome);

public record ResponsePixComImpressaoJson(ResponsePixCobrancaJson Cobranca, ResponseImpressaoJson Impressao);
