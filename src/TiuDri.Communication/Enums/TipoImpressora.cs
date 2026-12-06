namespace TiuDri.Communication.Enums;

public enum TipoImpressora
{
    /// <summary>Impressora instalada no Windows (USB). Recebe ESC/POS em modo RAW pelo spooler.</summary>
    Windows = 0,
    /// <summary>Impressora de rede (IP:porta, normalmente 9100).</summary>
    Rede = 1,
    /// <summary>Grava o cupom como texto numa pasta. Útil para testes.</summary>
    Arquivo = 2,
    /// <summary>Porta COM: impressora pareada por Bluetooth (o Windows cria uma porta COM) ou cabo serial.</summary>
    Serial = 3,
}
