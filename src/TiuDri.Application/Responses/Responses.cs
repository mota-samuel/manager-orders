using TiuDri.Domain.Enums;

namespace TiuDri.Application.Responses;

// Dados devolvidos para a tela (JSON).

public record ResponseErrorJson(IReadOnlyList<string> Erros)
{
    public ResponseErrorJson(string erro) : this([erro]) { }
    /// <summary>Todas as mensagens juntas, para exibir num aviso.</summary>
    public string Erro => string.Join(" ", Erros);
}

public record ResponseIdJson(int Id);

public record ResponseDispositivoJson(int Id, string Nome);
public record ResponseDispositivoDetalheJson(int Id, string Nome, string? IpPrimeiroAcesso, string? UserAgent, DateTime CriadoEm, bool Ativo);

public record ResponseItemCardapioJson(int Id, string Nome);
public record ResponseAdicionalCardapioJson(int Id, string Nome, decimal Preco);
public record ResponseProdutoCardapioJson(int Id, string Nome, string? Descricao, decimal Preco,
    IEnumerable<ResponseItemCardapioJson> Ingredientes, IEnumerable<ResponseAdicionalCardapioJson> Adicionais);
public record ResponseCategoriaCardapioJson(int Id, string Nome, IEnumerable<ResponseProdutoCardapioJson> Produtos);

public record ResponseCategoriaJson(int Id, string Nome, int Ordem, bool Ativo, int QtdProdutos);
public record ResponseIngredienteJson(int Id, string Nome, int QtdProdutos);
public record ResponseAdicionalJson(int Id, string Nome, decimal Preco, bool Ativo, int QtdProdutos);
public record ResponseProdutoJson(int Id, string Nome, string? Descricao, decimal Preco, int CategoriaId, string Categoria, bool Ativo,
    IEnumerable<int> IngredienteIds, IEnumerable<int> AdicionalIds);

public record ResponsePagamentoResumoJson(FormaPagamento Forma, decimal Valor);
public record ResponsePagamentoJson(FormaPagamento Forma, decimal Valor, decimal ValorRecebido);
public record ResponseAdicionalDoItemJson(string Nome, decimal Preco);

public record ResponseComandaResumoJson(int Id, TipoComanda Tipo, int? Mesa, string? Cliente, StatusComanda Status, string Identificacao,
    DateTime AbertaEm, string AbertaPor, DateTime? FechadaEm, DateTime? CanceladaEm, decimal Total, int QtdItens, int QtdPendentes,
    IEnumerable<ResponsePagamentoResumoJson> Pagamentos);

public record ResponseItemComandaJson(int Id, int ProdutoId, string NomeProduto, decimal PrecoUnitario, int Quantidade, string? Observacao,
    IEnumerable<string> SemIngredientes, IEnumerable<ResponseAdicionalDoItemJson> Adicionais, StatusItem Status,
    DateTime LancadoEm, string LancadoPor, DateTime? EnviadoEm, DateTime? CanceladoEm, string? CanceladoPor, decimal Total);

public record ResponseComandaJson(int Id, TipoComanda Tipo, int? Mesa, string? Cliente, StatusComanda Status, string Identificacao,
    DateTime AbertaEm, string AbertaPor, DateTime? FechadaEm, string? FechadaPor, DateTime? CanceladaEm, string? CanceladaPor,
    string? MotivoCancelamento, decimal Subtotal, decimal TaxaServico, decimal Desconto, decimal Total, decimal Troco,
    IEnumerable<ResponseItemComandaJson> Itens, IEnumerable<ResponsePagamentoJson> Pagamentos);

public record ResponsePainelJson(int QuantidadeMesas, decimal TaxaServicoPercentual, IEnumerable<ResponseComandaResumoJson> Comandas);

public record ResponseTotalPorFormaJson(FormaPagamento Forma, decimal Total);
public record ResponseHistoricoJson(DateOnly Data, decimal TotalVendido, int QtdFechadas, int QtdCanceladas,
    IEnumerable<ResponseTotalPorFormaJson> PorForma, IEnumerable<ResponseComandaResumoJson> Comandas);

public enum StatusImpressao { Impresso, SemImpressora, Erro }
public record ResponseImpressaoJson(StatusImpressao Status, string Mensagem)
{
    public bool Ok => Status != StatusImpressao.Erro;
}
/// <summary>Resultado de uma ação que mexe na comanda e pode imprimir algo.</summary>
public record ResponseComandaComImpressaoJson(ResponseComandaJson Comanda, ResponseImpressaoJson? Impressao);
public record ResponseSoImpressaoJson(ResponseImpressaoJson Impressao);

public record ResponseConfiguracaoJson(string NomeLoja, int QuantidadeMesas, decimal TaxaServicoPercentual, string? MensagemRodape);
public record ResponseImpressoraJson(int Id, string Nome, TipoImpressora Tipo, string Destino, int Colunas, bool RemoverAcentos, bool CortarPapel);
public record ResponseImpressorasDoSistemaJson(bool Windows, IReadOnlyList<string> Impressoras);
public record ResponseDestinoImpressaoJson(TipoDocumento Tipo, string Rotulo, int? ImpressoraId, int Copias);
