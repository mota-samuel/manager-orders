namespace TiuDri.Application.UseCases.Mesas.FazerPedidoCliente;

public class FazerPedidoClienteValidator : AbstractValidator<RequestPedidoClienteJson>
{
    public const int MaximoLinhas = 20;
    public const int MaximoQuantidade = 10;

    public FazerPedidoClienteValidator()
    {
        RuleFor(r => r.Itens).NotEmpty().WithMessage(MensagensDeErro.PEDIDO_CLIENTE_VAZIO);
        RuleFor(r => r.Itens!.Count).LessThanOrEqualTo(MaximoLinhas).When(r => r.Itens is not null)
            .WithMessage(MensagensDeErro.PEDIDO_CLIENTE_GRANDE);
        RuleForEach(r => r.Itens).ChildRules(i =>
        {
            i.RuleFor(x => x.Quantidade).InclusiveBetween(1, MaximoQuantidade).WithMessage(MensagensDeErro.PEDIDO_CLIENTE_QUANTIDADE);
            i.RuleFor(x => x.Observacao).MaximumLength(200);
        });
        RuleFor(r => r.Nome).MaximumLength(40);
    }
}
