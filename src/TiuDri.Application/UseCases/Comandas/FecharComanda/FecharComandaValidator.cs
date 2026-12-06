namespace TiuDri.Application.UseCases.Comandas.FecharComanda;

public class FecharComandaValidator : AbstractValidator<RequestFecharComandaJson>
{
    public FecharComandaValidator()
    {
        RuleFor(r => r.Desconto).GreaterThanOrEqualTo(0).WithMessage(MensagensDeErro.DESCONTO_OU_TAXA_NEGATIVOS);
        RuleFor(r => r.TaxaServico).GreaterThanOrEqualTo(0).WithMessage(MensagensDeErro.DESCONTO_OU_TAXA_NEGATIVOS);
        RuleForEach(r => r.Pagamentos).ChildRules(p =>
        {
            p.RuleFor(x => x.Forma).IsInEnum().WithMessage(MensagensDeErro.FORMA_PAGAMENTO_INVALIDA);
            p.RuleFor(x => x.Valor).GreaterThan(0).WithMessage(MensagensDeErro.PAGAMENTO_ZERADO);
        });
    }
}
