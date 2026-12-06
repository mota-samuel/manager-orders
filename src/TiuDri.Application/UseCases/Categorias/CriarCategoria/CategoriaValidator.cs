namespace TiuDri.Application.UseCases.Categorias.CriarCategoria;

public class CategoriaValidator : AbstractValidator<RequestCategoriaJson>
{
    public CategoriaValidator()
    {
        RuleFor(r => r.Nome).NotEmpty().WithMessage(MensagensDeErro.NOME_OBRIGATORIO);
    }
}
