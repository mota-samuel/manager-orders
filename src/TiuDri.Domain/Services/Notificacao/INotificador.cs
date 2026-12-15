namespace TiuDri.Domain.Services.Notificacao;

/// <summary>Avisa os aparelhos conectados que algo mudou, para as telas se atualizarem.</summary>
public interface INotificador
{
    void Publicar(string evento);
}

public static class Eventos
{
    public const string Comandas = "comandas";
    public const string Cardapio = "cardapio";
    /// <summary>Cliente chamou o garçom, pediu a conta ou fez pedido pelo celular (o painel toca um som).</summary>
    public const string Chamados = "chamados";
    /// <summary>Aparelho novo pedindo acesso (o caixa e os gerentes veem o aviso para aprovar).</summary>
    public const string Acessos = "acessos";
}
