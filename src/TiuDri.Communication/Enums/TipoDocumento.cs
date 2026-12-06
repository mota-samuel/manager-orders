namespace TiuDri.Communication.Enums;

/// <summary>Cada tipo de documento pode sair numa impressora diferente.</summary>
public enum TipoDocumento
{
    PedidoCozinha = 0,
    AlteracaoCancelamento = 1,
    PreConta = 2,
    ComprovanteFechamento = 3,
    /// <summary>Bebidas que o cliente quer receber agora, sem esperar o lanche.</summary>
    PedidoBebidas = 4,
    /// <summary>Aviso no balcão de que a comanda mudou de mesa (a cozinha recebe pelo "Alteração / cancelamento").</summary>
    TrocaDeMesa = 5,
}
