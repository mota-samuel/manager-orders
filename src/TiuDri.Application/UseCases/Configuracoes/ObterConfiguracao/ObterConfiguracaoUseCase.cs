namespace TiuDri.Application.UseCases.Configuracoes.ObterConfiguracao;

public class ObterConfiguracaoUseCase(IConfiguracaoRepository configuracoes) : IObterConfiguracaoUseCase
{
    public async Task<ResponseConfiguracaoJson> Execute()
    {
        var c = await configuracoes.Obter();
        return new(c.NomeLoja, c.QuantidadeMesas, c.TaxaServicoPercentual, c.MensagemRodape, c.Slogan);
    }
}
