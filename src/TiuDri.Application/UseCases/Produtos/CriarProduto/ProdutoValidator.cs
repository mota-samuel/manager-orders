namespace TiuDri.Application.UseCases.Produtos.CriarProduto;

public class ProdutoValidator : AbstractValidator<RequestProdutoJson>
{
    public ProdutoValidator()
    {
        RuleFor(r => r.Nome).NotEmpty().WithMessage(MensagensDeErro.NOME_OBRIGATORIO);
        RuleFor(r => r.Preco).GreaterThanOrEqualTo(0).WithMessage(MensagensDeErro.PRECO_NEGATIVO);
        RuleFor(r => r.CategoriaId).GreaterThan(0).WithMessage(MensagensDeErro.CATEGORIA_OBRIGATORIA);
    }
}
