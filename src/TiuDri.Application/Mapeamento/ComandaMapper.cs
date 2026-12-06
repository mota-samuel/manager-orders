using TiuDri.Communication.Responses;
using TiuDri.Domain.Entities;
using TiuDri.Domain.Enums;

namespace TiuDri.Application.Mapeamento;

public static class ComandaMapper
{
    public static ResponseComandaResumoJson ParaResumo(this Comanda c) => new(
        c.Id, c.Tipo.ParaComunicacao(), c.Mesa, c.Cliente, c.Status.ParaComunicacao(), c.Identificacao, c.AbertaEm, c.AbertaPor, c.FechadaEm, c.CanceladaEm,
        c.Total, c.ItensAtivos.Sum(i => i.Quantidade), c.Itens.Count(i => i.Status == StatusItem.Pendente),
        c.Pagamentos.Select(p => new ResponsePagamentoResumoJson(p.Forma.ParaComunicacao(), p.Valor)).ToList());

    public static ResponseComandaJson ParaResposta(this Comanda c) => new(
        c.Id, c.Tipo.ParaComunicacao(), c.Mesa, c.Cliente, c.Status.ParaComunicacao(), c.Identificacao,
        c.AbertaEm, c.AbertaPor, c.FechadaEm, c.FechadaPor, c.CanceladaEm, c.CanceladaPor, c.MotivoCancelamento,
        c.Subtotal, c.TaxaServico, c.Desconto, c.Total, c.Troco,
        c.Itens.OrderBy(i => i.Id).Select(ParaResposta).ToList(),
        c.Pagamentos.Select(p => new ResponsePagamentoJson(p.Forma.ParaComunicacao(), p.Valor, p.ValorRecebido, p.Parcial)).ToList(),
        c.SubtotalEmAberto, c.JaRecebido, c.Restante, c.Parciais.OrderBy(p => p.Numero).Select(ParaResposta).ToList());

    public static ResponseRecebimentoParcialJson ParaResposta(this RecebimentoParcial p) => new(
        p.Numero, p.RecebidoEm, p.RecebidoPor, p.Subtotal, p.TaxaServico, p.Desconto, p.Total, p.Troco);

    public static ResponseItemComandaJson ParaResposta(this ItemComanda i) => new(
        i.Id, i.ProdutoId, i.NomeProduto, i.PrecoUnitario, i.Quantidade, i.Observacao, i.SemIngredientes,
        i.Adicionais.Select(a => new ResponseAdicionalDoItemJson(a.Nome, a.Preco)).ToList(), i.AjusteTroca, i.Bebida, i.EntregarAgora, i.Status.ParaComunicacao(),
        i.LancadoEm, i.LancadoPor, i.EnviadoEm, i.CanceladoEm, i.CanceladoPor, i.Total, i.Parcial);
}
