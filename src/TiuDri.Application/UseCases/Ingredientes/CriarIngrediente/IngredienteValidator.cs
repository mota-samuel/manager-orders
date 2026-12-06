namespace TiuDri.Application.UseCases.Ingredientes.CriarIngrediente;

public class IngredienteValidator : AbstractValidator<RequestIngredienteJson>
{
    public IngredienteValidator()
    {
        RuleFor(r => r.Nome).NotEmpty().WithMessage(MensagensDeErro.NOME_OBRIGATORIO);
    }
}
