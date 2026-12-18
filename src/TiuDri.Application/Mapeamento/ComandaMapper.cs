using TiuDri.Communication.Responses;
using TiuDri.Domain.Entities;
using TiuDri.Domain.Enums;

namespace TiuDri.Application.Mapeamento;

public static class ComandaMapper
{
    public static ResponseComandaResumoJson ParaResumo(this Comanda c) => new(
        c.Id, c.Tipo.ParaComunicacao(), c.Mesa, c.Cliente, c.Status.ParaComunicacao(), c.Identificacao, c.AbertaEm, c.AbertaPor, c.FechadaEm, c.CanceladaEm,
        c.Total, c.ItensAtivos.Sum(i => i.Quantidade), c.Itens.Count(i => i.Status == StatusItem.Pendente), c.ItensDoClienteAConferir.Count(), c.UltimoEnvioEm,
        c.Pagamentos.Select(p => new ResponsePagamentoResumoJson(p.Forma.ParaComunicacao(), p.Valor)).ToList(), c.Consumo.ParaComunicacao());

    public static ResponseComandaJson ParaResposta(this Comanda c) => new(
        c.Id, c.Tipo.ParaComunicacao(), c.Mesa, c.Cliente, c.Status.ParaComunicacao(), c.Identificacao,
        c.AbertaEm, c.AbertaPor, c.FechadaEm, c.FechadaPor, c.CanceladaEm, c.CanceladaPor, c.MotivoCancelamento,
        c.Subtotal, c.TaxaServico, c.Desconto, c.Total, c.Troco,
        c.Itens.OrderBy(i => i.Id).Select(i => i.ParaResposta(c.ConsumoDe(i))).ToList(),
        c.Pagamentos.Select(p => new ResponsePagamentoJson(p.Forma.ParaComunicacao(), p.Valor, p.ValorRecebido, p.Parcial)).ToList(),
        c.SubtotalEmAberto, c.JaRecebido, c.Restante, c.Parciais.OrderBy(p => p.Numero).Select(ParaResposta).ToList(), c.Consumo.ParaComunicacao());

    public static ResponseRecebimentoParcialJson ParaResposta(this RecebimentoParcial p) => new(
        p.Numero, p.RecebidoEm, p.RecebidoPor, p.Subtotal, p.TaxaServico, p.Desconto, p.Total, p.Troco);

    public static ResponseItemComandaJson ParaResposta(this ItemComanda i, FormaConsumo consumo) => new(
        i.Id, i.ProdutoId, i.NomeProduto, i.PrecoUnitario, i.Quantidade, i.Observacao, i.SemIngredientes,
        i.Adicionais.Select(a => new ResponseAdicionalDoItemJson(a.Nome, a.Preco, a.Quantidade)).ToList(), i.AjusteTroca, i.Bebida, i.EntregarAgora, i.Status.ParaComunicacao(),
        i.LancadoEm, i.LancadoPor, i.EnviadoEm, i.CanceladoEm, i.CanceladoPor, i.Total, i.Parcial, i.PeloCliente,
        i.Retirados.Select(r => new ResponseIngredienteRetiradoJson(r.Nome, r.Quantidade, r.DeTotal, r.Desconto)).ToList(), i.DescontoRetirada, consumo.ParaComunicacao(), i.ProntoEm);

    public static ResponseChamadoJson ParaResposta(this Chamado c) => new(c.Id, c.Mesa, c.Tipo.ParaComunicacao(), c.CriadoEm);

    /// <summary>A conta como o cliente vê no celular: sem nomes da equipe nem itens cancelados.</summary>
    public static ResponseContaClienteJson ParaContaDoCliente(this Comanda? c) => c is null
        ? new([], 0, 0, 0)
        : new(c.ItensAtivos.OrderBy(i => i.LancadoEm).Select(i => new ResponseItemContaClienteJson(
                i.NomeProduto, i.Quantidade,
                [.. i.SemIngredientes.Select(s => "sem " + s), .. i.Adicionais.Select(a => "com " + a.Texto),
                    .. (string.IsNullOrWhiteSpace(i.Observacao) ? Array.Empty<string>() : [i.Observacao!])],
                i.Total,
                i.Pago ? "Pago" : i.Status == StatusItem.Pendente ? "Aguardando confirmação" : "Confirmado")).ToList(),
            c.Total, c.JaRecebido, c.Restante);
}
