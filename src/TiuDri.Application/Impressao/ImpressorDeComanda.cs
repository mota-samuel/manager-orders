using TiuDri.Communication.Responses;
using TiuDri.Domain.Entities;
using TiuDri.Domain.Enums;
using TiuDri.Domain.Repositories;
using TiuDri.Domain.Services.Relogio;
using TiuDri.Domain.Services.UsuarioLogado;

namespace TiuDri.Application.Impressao;

public class ImpressorDeComanda(
    IServicoImpressao impressao,
    IConfiguracaoRepository configuracoes,
    IUsuarioLogado usuario,
    IRelogio relogio) : IImpressorDeComanda
{
    private string Atendente => usuario.Obter().Nome;

    /// <summary>
    /// Imprime o pedido: bebidas para entregar agora saem num cupom próprio (documento "Bebidas");
    /// o resto, incluindo bebidas que vão junto com o lanche, sai no cupom da cozinha.
    /// </summary>
    public async Task<ResponseImpressaoJson> Pedido(Comanda comanda, IEnumerable<ItemComanda> itens, bool reimpressao = false)
    {
        var lista = itens.ToList();
        var agora = lista.Where(i => i.Bebida && i.EntregarAgora).ToList();
        var cozinha = lista.Except(agora).ToList();
        var resultados = new List<(string Doc, ResponseImpressaoJson R)>();

        if (agora.Count > 0)
        {
            var colunas = await impressao.ColunasPara(TipoDocumento.PedidoBebidas);
            resultados.Add(("Bebidas", await impressao.Imprimir(TipoDocumento.PedidoBebidas,
                Documentos.PedidoBebidas(comanda, agora, Atendente, relogio.Agora, colunas, reimpressao))));
        }
        if (cozinha.Count > 0 || agora.Count == 0)
        {
            var colunas = await impressao.ColunasPara(TipoDocumento.PedidoCozinha);
            resultados.Add(("Cozinha", await impressao.Imprimir(TipoDocumento.PedidoCozinha,
                Documentos.PedidoCozinha(comanda, cozinha, Atendente, relogio.Agora, colunas, reimpressao))));
        }
        return Juntar(resultados);
    }

    /// <summary>Junta o resultado de duas impressões: vale o pior status, com a mensagem de cada cupom.</summary>
    private static ResponseImpressaoJson Juntar(IReadOnlyList<(string Doc, ResponseImpressaoJson R)> r) => r.Count == 1 ? r[0].R
        : new(r.Select(x => x.R.Status).Max(), string.Join(" ", r.Select(x => $"{x.Doc}: {x.R.Mensagem}")));

    public async Task<ResponseImpressaoJson> Alteracao(Comanda comanda, ItemComanda antes, ItemComanda depois)
    {
        var colunas = await impressao.ColunasPara(TipoDocumento.AlteracaoCancelamento);
        return await impressao.Imprimir(TipoDocumento.AlteracaoCancelamento,
            Documentos.Alteracao(comanda, antes, depois, Atendente, relogio.Agora, colunas));
    }

    public async Task<ResponseImpressaoJson> Cancelamento(Comanda comanda, IEnumerable<ItemComanda> itens, string? motivo = null)
    {
        var colunas = await impressao.ColunasPara(TipoDocumento.AlteracaoCancelamento);
        return await impressao.Imprimir(TipoDocumento.AlteracaoCancelamento,
            Documentos.Cancelamento(comanda, itens, Atendente, relogio.Agora, colunas, motivo));
    }

    public async Task<ResponseImpressaoJson> PreConta(Comanda comanda, int? pessoas = null)
    {
        var colunas = await impressao.ColunasPara(TipoDocumento.PreConta);
        var cfg = await configuracoes.Obter();
        return await impressao.Imprimir(TipoDocumento.PreConta,
            Documentos.PreConta(comanda, cfg, Atendente, relogio.Agora, colunas, pessoas));
    }

    public async Task<ResponseImpressaoJson> CobrancaPix(Comanda comanda, decimal valor, IEnumerable<ItemComanda> itens, decimal taxa, decimal desconto)
    {
        var colunas = await impressao.ColunasPara(TipoDocumento.ComprovanteFechamento);
        var cfg = await configuracoes.Obter();
        return await impressao.Imprimir(TipoDocumento.ComprovanteFechamento,
            Documentos.CobrancaPix(comanda, cfg, valor, itens, taxa, desconto, Atendente, relogio.Agora, colunas));
    }

    public async Task<ResponseImpressaoJson> Comprovante(Comanda comanda, bool reimpressao = false)
    {
        var colunas = await impressao.ColunasPara(TipoDocumento.ComprovanteFechamento);
        var cfg = await configuracoes.Obter();
        return await impressao.Imprimir(TipoDocumento.ComprovanteFechamento,
            Documentos.Comprovante(comanda, cfg, relogio.Agora, colunas, reimpressao));
    }

    public async Task<ResponseImpressaoJson> ComprovanteParcial(Comanda comanda, RecebimentoParcial parcial)
    {
        var colunas = await impressao.ColunasPara(TipoDocumento.ComprovanteFechamento);
        var cfg = await configuracoes.Obter();
        return await impressao.Imprimir(TipoDocumento.ComprovanteFechamento,
            Documentos.ComprovanteParcial(comanda, parcial, cfg, colunas));
    }

    public async Task<ResponseImpressaoJson> TrocaDeMesa(Comanda comanda, MudancaDeLocal mudanca)
    {
        var emPreparo = comanda.ItensEnviados.ToList();
        var resultados = new List<(string Doc, ResponseImpressaoJson R)>();
        // Mesma impressora para cozinha e balcão: um cupom só (o da cozinha, se houver o que avisar).
        var mesmaImpressora = await impressao.ImpressoraPara(TipoDocumento.AlteracaoCancelamento)
            == await impressao.ImpressoraPara(TipoDocumento.TrocaDeMesa);

        if (emPreparo.Count > 0)
        {
            var colunas = await impressao.ColunasPara(TipoDocumento.AlteracaoCancelamento);
            resultados.Add(("Cozinha", await impressao.Imprimir(TipoDocumento.AlteracaoCancelamento,
                Documentos.TrocaDeMesa(comanda, mudanca, emPreparo, true, Atendente, relogio.Agora, colunas))));
        }
        // Só mudou comer aqui/levar/retirada: interessa à cozinha (embalar ou não), não ao balcão.
        if (mudanca.MudouLugar && (emPreparo.Count == 0 || !mesmaImpressora))
        {
            var colunas = await impressao.ColunasPara(TipoDocumento.TrocaDeMesa);
            resultados.Add(("Balcão", await impressao.Imprimir(TipoDocumento.TrocaDeMesa,
                Documentos.TrocaDeMesa(comanda, mudanca, comanda.ItensAtivos, false, Atendente, relogio.Agora, colunas))));
        }
        return Juntar(resultados);
    }
}
