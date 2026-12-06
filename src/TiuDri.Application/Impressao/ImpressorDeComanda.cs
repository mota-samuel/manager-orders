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

    public async Task<ResponseImpressaoJson> Pedido(Comanda comanda, IEnumerable<ItemComanda> itens, bool reimpressao = false)
    {
        var colunas = await impressao.ColunasPara(TipoDocumento.PedidoCozinha);
        return await impressao.Imprimir(TipoDocumento.PedidoCozinha,
            Documentos.PedidoCozinha(comanda, itens, Atendente, relogio.Agora, colunas, reimpressao));
    }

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

    public async Task<ResponseImpressaoJson> PreConta(Comanda comanda)
    {
        var colunas = await impressao.ColunasPara(TipoDocumento.PreConta);
        var cfg = await configuracoes.Obter();
        return await impressao.Imprimir(TipoDocumento.PreConta,
            Documentos.PreConta(comanda, cfg, Atendente, relogio.Agora, colunas));
    }

    public async Task<ResponseImpressaoJson> Comprovante(Comanda comanda, bool reimpressao = false)
    {
        var colunas = await impressao.ColunasPara(TipoDocumento.ComprovanteFechamento);
        var cfg = await configuracoes.Obter();
        return await impressao.Imprimir(TipoDocumento.ComprovanteFechamento,
            Documentos.Comprovante(comanda, cfg, relogio.Agora, colunas, reimpressao));
    }
}
