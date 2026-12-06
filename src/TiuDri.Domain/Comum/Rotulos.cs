using TiuDri.Domain.Enums;

namespace TiuDri.Domain.Comum;

public static class Rotulos
{
    public static string De(TipoDocumento t) => t switch
    {
        TipoDocumento.PedidoCozinha => "Pedido para cozinha",
        TipoDocumento.AlteracaoCancelamento => "Alteração / cancelamento / troca de mesa (cozinha)",
        TipoDocumento.PreConta => "Pré-conta (conferência)",
        TipoDocumento.ComprovanteFechamento => "Comprovante de fechamento",
        TipoDocumento.PedidoBebidas => "Bebidas para entregar agora",
        TipoDocumento.TrocaDeMesa => "Troca de mesa (aviso no balcão)",
        _ => t.ToString(),
    };

    /// <summary>Como sai nos cupons.</summary>
    public static string De(FormaConsumo f) => f switch
    {
        FormaConsumo.Aqui => "COMER AQUI",
        FormaConsumo.Levar => "PARA LEVAR",
        FormaConsumo.Retirada => "RETIRADA",
        _ => f.ToString(),
    };

    public static string De(FormaPagamento f) => f switch
    {
        FormaPagamento.Dinheiro => "Dinheiro",
        FormaPagamento.Pix => "Pix",
        FormaPagamento.Cartao => "Cartão",
        _ => f.ToString(),
    };
}
