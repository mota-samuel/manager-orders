using TiuDri.Domain.Enums;

namespace TiuDri.Application.Requests;

// Dados recebidos da tela (JSON). Um record por operação.

public record RequestRegistrarDispositivoJson(string? Nome);
public record RequestAtualizarDispositivoJson(string? Nome, bool Ativo);

public record RequestCategoriaJson(string? Nome, int Ordem, bool Ativo = true);
public record RequestIngredienteJson(string? Nome);
public record RequestAdicionalJson(string? Nome, decimal Preco, bool Ativo = true);
public record RequestProdutoJson(string? Nome, string? Descricao, decimal Preco, int CategoriaId, bool Ativo,
    List<int>? IngredienteIds, List<int>? AdicionalIds);

public record RequestAbrirComandaJson(TipoComanda Tipo, int? Mesa, string? Cliente);
/// <summary>Listas nulas = manter como estão (edição só de quantidade/observação).</summary>
public record RequestItemJson(int ProdutoId, int Quantidade, string? Observacao, List<int>? SemIngredienteIds, List<int>? AdicionalIds);
public record RequestPagamentoJson(FormaPagamento Forma, decimal Valor);
public record RequestFecharComandaJson(decimal Desconto, decimal TaxaServico, List<RequestPagamentoJson>? Pagamentos);
public record RequestCancelarComandaJson(string? Motivo);

public record RequestConfiguracaoJson(string? NomeLoja, int QuantidadeMesas, decimal TaxaServicoPercentual, string? MensagemRodape);
public record RequestImpressoraJson(string? Nome, TipoImpressora Tipo, string? Destino, int Colunas, bool RemoverAcentos, bool CortarPapel);
public record RequestDestinoImpressaoJson(TipoDocumento Tipo, int? ImpressoraId, int Copias);
