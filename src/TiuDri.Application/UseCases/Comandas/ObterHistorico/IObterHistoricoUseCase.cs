namespace TiuDri.Application.UseCases.Comandas.ObterHistorico;

public interface IObterHistoricoUseCase
{
    Task<ResponseHistoricoJson> Execute(DateOnly? data);
}
