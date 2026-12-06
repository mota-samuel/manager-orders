namespace TiuDri.Application.UseCases.Mesas.ChamarAtendente;

public interface IChamarAtendenteUseCase
{
    Task Execute(int mesa, string token, RequestChamarJson request);
}
