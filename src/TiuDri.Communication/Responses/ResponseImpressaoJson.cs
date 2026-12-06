using TiuDri.Communication.Enums;

namespace TiuDri.Communication.Responses;

public record ResponseImpressaoJson(StatusImpressao Status, string Mensagem)
{
    public bool Ok => Status != StatusImpressao.Erro;
}
