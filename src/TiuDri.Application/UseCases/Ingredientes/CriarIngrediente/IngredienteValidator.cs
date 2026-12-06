namespace TiuDri.Application.UseCases.Ingredientes.CriarIngrediente;

public class IngredienteValidator : AbstractValidator<RequestIngredienteJson>
{
    public IngredienteValidator()
    {
        RuleFor(r => r.Nome).NotEmpty().WithMessage(MensagensDeErro.NOME_OBRIGATORIO);
        RuleFor(r => r.ValorTroca).GreaterThanOrEqualTo(0).When(r => r.ValorTroca is not null).WithMessage(MensagensDeErro.PRECO_NEGATIVO);
        RuleFor(r => r.DescontoAoTirar).GreaterThanOrEqualTo(0).When(r => r.DescontoAoTirar is not null).WithMessage(MensagensDeErro.PRECO_NEGATIVO);
    }
}
