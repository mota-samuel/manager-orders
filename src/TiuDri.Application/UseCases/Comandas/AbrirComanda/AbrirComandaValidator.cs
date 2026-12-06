namespace TiuDri.Application.UseCases.Comandas.AbrirComanda;

public class AbrirComandaValidator : AbstractValidator<RequestAbrirComandaJson>
{
    public AbrirComandaValidator()
    {
        RuleFor(r => r.Tipo).IsInEnum().WithMessage(MensagensDeErro.TIPO_COMANDA_INVALIDO);
    }
}
