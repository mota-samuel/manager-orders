namespace TiuDri.Application.UseCases.Comandas.AdicionarItem;

public class ItemValidator : AbstractValidator<RequestItemJson>
{
    public ItemValidator()
    {
        RuleFor(r => r.Quantidade).InclusiveBetween(1, ItemComanda.QuantidadeMaxima).WithMessage(MensagensDeErro.QUANTIDADE_INVALIDA);
    }
}
