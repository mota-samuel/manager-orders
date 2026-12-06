namespace TiuDri.Application.UseCases.DestinosImpressao.AtualizarDestinos;

public class DestinoImpressaoValidator : AbstractValidator<RequestDestinoImpressaoJson>
{
    public DestinoImpressaoValidator()
    {
        RuleFor(r => r.Tipo).IsInEnum().WithMessage(MensagensDeErro.TIPO_DOCUMENTO_INVALIDO);
        RuleFor(r => r.Copias).InclusiveBetween(1, 5).WithMessage(MensagensDeErro.COPIAS_INVALIDAS);
    }
}
