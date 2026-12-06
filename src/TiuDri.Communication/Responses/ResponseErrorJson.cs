namespace TiuDri.Communication.Responses;

public record ResponseErrorJson(IReadOnlyList<string> Erros)
{
    public ResponseErrorJson(string erro) : this([erro]) { }
    /// <summary>Todas as mensagens juntas, para exibir num aviso.</summary>
    public string Erro => string.Join(" ", Erros);
}
