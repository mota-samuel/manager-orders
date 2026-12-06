namespace TiuDri.Communication.Requests;

public record RequestConfiguracaoJson(string? NomeLoja, int QuantidadeMesas, decimal TaxaServicoPercentual, string? MensagemRodape,
    string? Slogan = null);
