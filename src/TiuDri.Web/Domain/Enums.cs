namespace TiuDri.Web.Domain;

public enum TipoComanda { Mesa = 0, Balcao = 1 }

public enum StatusComanda { Aberta = 0, Fechada = 1, Cancelada = 2 }

/// <summary>Pendente = lançado mas ainda não enviado para a cozinha.</summary>
public enum StatusItem { Pendente = 0, Enviado = 1, Cancelado = 2 }

public enum FormaPagamento { Dinheiro = 0, Pix = 1, Cartao = 2 }

public enum TipoImpressora
{
    /// <summary>Impressora instalada no Windows (USB). Envia ESC/POS em modo RAW pelo spooler.</summary>
    Windows = 0,
    /// <summary>Impressora de rede (IP:porta, normalmente 9100).</summary>
    Rede = 1,
    /// <summary>Grava o cupom como texto numa pasta. Útil para testes.</summary>
    Arquivo = 2,
}

/// <summary>Cada tipo de documento pode sair numa impressora diferente.</summary>
public enum TipoDocumento
{
    PedidoCozinha = 0,
    AlteracaoCancelamento = 1,
    PreConta = 2,
    ComprovanteFechamento = 3,
}

public static class Rotulos
{
    public static string De(TipoDocumento t) => t switch
    {
        TipoDocumento.PedidoCozinha => "Pedido para cozinha",
        TipoDocumento.AlteracaoCancelamento => "Alteração / cancelamento",
        TipoDocumento.PreConta => "Pré-conta (conferência)",
        TipoDocumento.ComprovanteFechamento => "Comprovante de fechamento",
        _ => t.ToString(),
    };

    public static string De(FormaPagamento f) => f switch
    {
        FormaPagamento.Dinheiro => "Dinheiro",
        FormaPagamento.Pix => "Pix",
        FormaPagamento.Cartao => "Cartão",
        _ => f.ToString(),
    };
}
