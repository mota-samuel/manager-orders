namespace TiuDri.Web.Domain;

public class Dispositivo
{
    public int Id { get; set; }
    public string Token { get; set; } = "";
    public string Nome { get; set; } = "";
    public string? IpPrimeiroAcesso { get; set; }
    public string? UserAgent { get; set; }
    public DateTime CriadoEm { get; set; }
    public DateTime UltimoAcesso { get; set; }
    public bool Ativo { get; set; } = true;
}

public class Categoria
{
    public int Id { get; set; }
    public string Nome { get; set; } = "";
    public int Ordem { get; set; }
    public bool Ativo { get; set; } = true;
    public List<Produto> Produtos { get; set; } = new();
}

public class Produto
{
    public int Id { get; set; }
    public string Nome { get; set; } = "";
    public string? Descricao { get; set; }
    public decimal Preco { get; set; }
    public int CategoriaId { get; set; }
    public Categoria? Categoria { get; set; }
    public bool Ativo { get; set; } = true;
    /// <summary>Ingredientes que compõem o produto (podem ser retirados: "sem cebola").</summary>
    public List<Ingrediente> Ingredientes { get; set; } = new();
    /// <summary>Adicionais pagos que podem ser incluídos no produto.</summary>
    public List<Adicional> Adicionais { get; set; } = new();
}

public class Ingrediente
{
    public int Id { get; set; }
    public string Nome { get; set; } = "";
    public List<Produto> Produtos { get; set; } = new();
}

public class Adicional
{
    public int Id { get; set; }
    public string Nome { get; set; } = "";
    public decimal Preco { get; set; }
    public bool Ativo { get; set; } = true;
    public List<Produto> Produtos { get; set; } = new();
}

public class Comanda
{
    public int Id { get; set; }
    public TipoComanda Tipo { get; set; }
    public int? Mesa { get; set; }
    /// <summary>Nome do cliente ou identificação livre ("João", "Moto azul"...).</summary>
    public string? Cliente { get; set; }
    public StatusComanda Status { get; set; } = StatusComanda.Aberta;

    public DateTime AbertaEm { get; set; }
    public string AbertaPor { get; set; } = "";
    public DateTime? FechadaEm { get; set; }
    public string? FechadaPor { get; set; }
    public DateTime? CanceladaEm { get; set; }
    public string? CanceladaPor { get; set; }
    public string? MotivoCancelamento { get; set; }

    public decimal TaxaServico { get; set; }
    public decimal Desconto { get; set; }
    public decimal Troco { get; set; }

    public List<ItemComanda> Itens { get; set; } = new();
    public List<Pagamento> Pagamentos { get; set; } = new();

    public IEnumerable<ItemComanda> ItensAtivos => Itens.Where(i => i.Status != StatusItem.Cancelado);
    public decimal Subtotal => ItensAtivos.Sum(i => i.Total);
    public decimal Total => Subtotal + TaxaServico - Desconto;

    public string Identificacao =>
        (Tipo == TipoComanda.Mesa ? $"Mesa {Mesa}" : "Balcão")
        + (string.IsNullOrWhiteSpace(Cliente) ? "" : $" - {Cliente}");
}

public class ItemComanda
{
    public int Id { get; set; }
    public int ComandaId { get; set; }
    public Comanda? Comanda { get; set; }

    /// <summary>Referência ao produto. Nome e preço são copiados para o item,
    /// assim mudar o cardápio não altera pedidos antigos.</summary>
    public int ProdutoId { get; set; }
    public string NomeProduto { get; set; } = "";
    public decimal PrecoUnitario { get; set; }
    public int Quantidade { get; set; } = 1;
    public string? Observacao { get; set; }
    public List<string> SemIngredientes { get; set; } = new();
    public List<ItemAdicional> Adicionais { get; set; } = new();

    public StatusItem Status { get; set; } = StatusItem.Pendente;
    public DateTime LancadoEm { get; set; }
    public string LancadoPor { get; set; } = "";
    public DateTime? EnviadoEm { get; set; }
    public DateTime? CanceladoEm { get; set; }
    public string? CanceladoPor { get; set; }

    public decimal PrecoUnitarioComAdicionais => PrecoUnitario + Adicionais.Sum(a => a.Preco);
    public decimal Total => PrecoUnitarioComAdicionais * Quantidade;
}

public class ItemAdicional
{
    public string Nome { get; set; } = "";
    public decimal Preco { get; set; }
}

public class Pagamento
{
    public int Id { get; set; }
    public int ComandaId { get; set; }
    public FormaPagamento Forma { get; set; }
    /// <summary>Valor abatido da conta.</summary>
    public decimal Valor { get; set; }
    /// <summary>Valor entregue pelo cliente (só difere de Valor no dinheiro, quando há troco).</summary>
    public decimal ValorRecebido { get; set; }
}

public class Configuracao
{
    public int Id { get; set; } = 1;
    public string NomeLoja { get; set; } = "Tiu Dri Lanches";
    public int QuantidadeMesas { get; set; } = 10;
    public decimal TaxaServicoPercentual { get; set; }
    public string? MensagemRodape { get; set; } = "Obrigado pela preferência!";
}

public class Impressora
{
    public int Id { get; set; }
    public string Nome { get; set; } = "";
    public TipoImpressora Tipo { get; set; }
    /// <summary>Windows: nome da impressora no Windows. Rede: "ip:porta". Arquivo: pasta.</summary>
    public string Destino { get; set; } = "";
    /// <summary>Caracteres por linha. TM-T20X com papel de 80mm = 48.</summary>
    public int Colunas { get; set; } = 48;
    /// <summary>Use se os acentos saírem errados na impressão.</summary>
    public bool RemoverAcentos { get; set; }
    public bool CortarPapel { get; set; } = true;
}

public class DestinoImpressao
{
    public TipoDocumento Tipo { get; set; }
    public int? ImpressoraId { get; set; }
    public Impressora? Impressora { get; set; }
    public int Copias { get; set; } = 1;
}
