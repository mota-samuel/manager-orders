namespace TiuDri.Application.UseCases.Cardapio.ObterCardapio;

public interface IObterCardapioUseCase
{
    Task<List<ResponseCategoriaCardapioJson>> Execute();
}
