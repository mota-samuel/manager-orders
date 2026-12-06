namespace TiuDri.Application.UseCases.Impressoras.CriarImpressora;

public class ImpressoraValidator : AbstractValidator<RequestImpressoraJson>
{
    public ImpressoraValidator()
    {
        RuleFor(r => r.Nome).NotEmpty().WithMessage(MensagensDeErro.NOME_OBRIGATORIO);
        RuleFor(r => r.Tipo).IsInEnum().WithMessage(MensagensDeErro.TIPO_IMPRESSORA_INVALIDO);
        RuleFor(r => r.Destino).NotEmpty().WithMessage(MensagensDeErro.DESTINO_IMPRESSORA_OBRIGATORIO);
        RuleFor(r => r.Colunas).InclusiveBetween(20, 80).WithMessage(MensagensDeErro.COLUNAS_INVALIDAS);
    }
}
