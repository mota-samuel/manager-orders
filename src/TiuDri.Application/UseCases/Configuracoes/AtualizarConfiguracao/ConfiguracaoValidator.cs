namespace TiuDri.Application.UseCases.Configuracoes.AtualizarConfiguracao;

public class ConfiguracaoValidator : AbstractValidator<RequestConfiguracaoJson>
{
    public ConfiguracaoValidator()
    {
        RuleFor(r => r.NomeLoja).NotEmpty().WithMessage(MensagensDeErro.NOME_LOJA_OBRIGATORIO);
        RuleFor(r => r.QuantidadeMesas).InclusiveBetween(0, 200).WithMessage(MensagensDeErro.QUANTIDADE_MESAS_INVALIDA);
        RuleFor(r => r.TaxaServicoPercentual).InclusiveBetween(0, 100).WithMessage(MensagensDeErro.TAXA_SERVICO_INVALIDA);
    }
}
