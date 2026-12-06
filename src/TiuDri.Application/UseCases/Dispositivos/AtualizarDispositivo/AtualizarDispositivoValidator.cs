namespace TiuDri.Application.UseCases.Dispositivos.AtualizarDispositivo;

public class AtualizarDispositivoValidator : AbstractValidator<RequestAtualizarDispositivoJson>
{
    public AtualizarDispositivoValidator()
    {
        RuleFor(r => r.Nome).NotEmpty().WithMessage(MensagensDeErro.NOME_OBRIGATORIO)
            .MaximumLength(Dispositivo.TamanhoMaximoNome)
            .WithMessage(string.Format(MensagensDeErro.NOME_MUITO_LONGO, Dispositivo.TamanhoMaximoNome));
    }
}
