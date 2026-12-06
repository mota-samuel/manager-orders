namespace TiuDri.Application.UseCases.Comandas.ReceberItens;

public class ReceberItensValidator : AbstractValidator<RequestReceberItensJson>
{
    public ReceberItensValidator()
    {
        RuleFor(r => r.ItemIds).NotEmpty().WithMessage(MensagensDeErro.NENHUM_ITEM_SELECIONADO);
        RuleFor(r => r.Desconto).GreaterThanOrEqualTo(0).WithMessage(MensagensDeErro.DESCONTO_OU_TAXA_NEGATIVOS);
        RuleFor(r => r.TaxaServico).GreaterThanOrEqualTo(0).WithMessage(MensagensDeErro.DESCONTO_OU_TAXA_NEGATIVOS);
        RuleForEach(r => r.Pagamentos).ChildRules(p =>
        {
            p.RuleFor(x => x.Forma).IsInEnum().WithMessage(MensagensDeErro.FORMA_PAGAMENTO_INVALIDA);
            p.RuleFor(x => x.Valor).GreaterThan(0).WithMessage(MensagensDeErro.PAGAMENTO_ZERADO);
        });
    }
}
