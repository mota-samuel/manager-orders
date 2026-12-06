namespace TiuDri.Application.UseCases.Dispositivos.RegistrarDispositivo;

public class RegistrarDispositivoValidator : AbstractValidator<RequestRegistrarDispositivoJson>
{
    public RegistrarDispositivoValidator()
    {
        RuleFor(r => r.Nome).NotEmpty().WithMessage(MensagensDeErro.NOME_OBRIGATORIO)
            .MaximumLength(Dispositivo.TamanhoMaximoNome)
            .WithMessage(string.Format(MensagensDeErro.NOME_MUITO_LONGO, Dispositivo.TamanhoMaximoNome));
    }
}
