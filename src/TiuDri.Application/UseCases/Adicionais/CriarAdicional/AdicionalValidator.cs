namespace TiuDri.Application.UseCases.Adicionais.CriarAdicional;

public class AdicionalValidator : AbstractValidator<RequestAdicionalJson>
{
    public AdicionalValidator()
    {
        RuleFor(r => r.Nome).NotEmpty().WithMessage(MensagensDeErro.NOME_OBRIGATORIO);
        RuleFor(r => r.Preco).GreaterThanOrEqualTo(0).WithMessage(MensagensDeErro.PRECO_NEGATIVO);
    }
}
