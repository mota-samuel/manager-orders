using TiuDri.Domain.Comum;
using TiuDri.Domain.Entities;
using TiuDri.Domain.Enums;
using TiuDri.Domain.Impressao;

namespace TiuDri.Application.Impressao;

/// <summary>Layouts dos cupons impressos.</summary>
public static class Documentos
{
    private static string Hora(DateTime d) => d.ToString("dd/MM/yyyy HH:mm");

    /// <summary>
    /// Título de aviso em letra grande ("*** ALTERAÇÃO ***"). No papel de 58 mm cabe metade dos
    /// caracteres em letra grande, então os asteriscos diminuem para não quebrar a linha.
    /// </summary>
    private static void Aviso(Cupom c, string texto)
    {
        var largura = c.Colunas / 2;
        var titulo = new[] { $"*** {texto} ***", $"* {texto} *", texto }.FirstOrDefault(t => t.Length <= largura) ?? texto;
        c.Centro(titulo, Tamanho.Grande, true);
    }

    private static void Cabecalho(Cupom c, Comanda comanda, DateTime agora, string atendente)
    {
        c.Centro(comanda.Local, Tamanho.Grande, true);
        if (comanda.Consumo != FormaConsumo.Aqui) Aviso(c, Rotulos.De(comanda.Consumo));
        if (!string.IsNullOrWhiteSpace(comanda.Cliente))
            c.Centro(comanda.Cliente!, Tamanho.Alto, true);
        c.Colunado($"Comanda #{comanda.Id}", Hora(agora));
        c.Texto($"Atendente: {atendente}");
        c.Separador();
    }

    /// <summary>
    /// Descrição do item para a cozinha: quantidade, forma de consumo (quando é diferente da comanda),
    /// retiradas, adicionais e observação.
    /// </summary>
    private static void ItemCozinha(Cupom c, Comanda comanda, ItemComanda i)
    {
        c.Texto($"{i.Quantidade}x {i.NomeProduto.ToUpperInvariant()}", tam: Tamanho.Alto, negrito: true);
        if (comanda.ConsumoDe(i) is var forma && forma != comanda.Consumo)
            c.Texto(">> " + Rotulos.De(forma), tam: Tamanho.Alto, negrito: true, recuo: 3);
        if (i.SemIngredientes.Count > 0)
            c.Texto("SEM: " + string.Join(", ", i.SemIngredientes), negrito: true, recuo: 3);
        if (i.Adicionais.Count > 0)
            c.Texto("COM: " + string.Join(", ", i.Adicionais.Select(a => "+" + a.Texto)), negrito: true, recuo: 3);
        if (!string.IsNullOrWhiteSpace(i.Observacao))
            c.Texto("OBS: " + i.Observacao, recuo: 3);
    }

    public static Cupom PedidoCozinha(Comanda comanda, IEnumerable<ItemComanda> itens, string atendente,
        DateTime agora, int colunas, bool reimpressao = false)
    {
        var c = new Cupom(colunas);
        c.Centro(reimpressao ? "*** REIMPRESSÃO ***" : "PEDIDO", Tamanho.Alto, true);
        Cabecalho(c, comanda, agora, atendente);
        var lista = itens.ToList();
        foreach (var i in lista.Where(i => !i.Bebida))
        {
            ItemCozinha(c, comanda, i);
            c.Separador();
        }
        // Bebidas que vão junto com o lanche: no fim, separadas, para montar a bandeja.
        var bebidas = lista.Where(i => i.Bebida).ToList();
        if (bebidas.Count > 0)
        {
            c.Centro("BEBIDAS - JUNTO COM O LANCHE", negrito: true);
            c.Separador();
            foreach (var i in bebidas)
            {
                ItemCozinha(c, comanda, i);
                c.Separador();
            }
        }
        return c;
    }

    /// <summary>Bebidas que o cliente quer agora, sem esperar o lanche.</summary>
    public static Cupom PedidoBebidas(Comanda comanda, IEnumerable<ItemComanda> itens, string atendente,
        DateTime agora, int colunas, bool reimpressao = false)
    {
        var c = new Cupom(colunas);
        if (reimpressao) c.Centro("*** REIMPRESSÃO ***", negrito: true);
        Aviso(c, "BEBIDAS");
        c.Centro("ENTREGAR AGORA", Tamanho.Alto, true);
        Cabecalho(c, comanda, agora, atendente);
        foreach (var i in itens)
        {
            ItemCozinha(c, comanda, i);
            c.Separador();
        }
        return c;
    }

    public static Cupom Alteracao(Comanda comanda, ItemComanda antes, ItemComanda depois, string atendente,
        DateTime agora, int colunas)
    {
        var c = new Cupom(colunas);
        Aviso(c, "ALTERAÇÃO");
        Cabecalho(c, comanda, agora, atendente);
        c.Texto("ERA:", negrito: true);
        ItemCozinha(c, comanda, antes);
        c.Separador('=');
        c.Texto("AGORA:", negrito: true);
        ItemCozinha(c, comanda, depois);
        c.Separador();
        return c;
    }

    /// <summary>
    /// Aviso de troca de mesa. Na cozinha lista o que está em preparo (para entregar no lugar certo);
    /// no balcão lista tudo o que a comanda tem.
    /// </summary>
    public static Cupom TrocaDeMesa(Comanda comanda, MudancaDeLocal mudanca, IEnumerable<ItemComanda> itens, bool paraCozinha,
        string atendente, DateTime agora, int colunas)
    {
        var c = new Cupom(colunas);
        // Mesmo lugar, só mudou comer aqui/levar/retirada.
        var soConsumo = !mudanca.MudouLugar;
        Aviso(c, soConsumo ? "ALTERAÇÃO" : "MUDOU DE MESA");
        if (soConsumo)
        {
            c.Centro(comanda.Local, Tamanho.Grande, true);
            c.Centro($"ERA: {mudanca.De}", Tamanho.Alto, true);
            c.Centro($"AGORA: {mudanca.Para}", Tamanho.Alto, true);
        }
        else
        {
            c.Centro($"DE: {mudanca.De}", Tamanho.Alto, true);
            c.Centro($"PARA: {mudanca.Para}", Tamanho.Grande, true);
            if (comanda.Consumo != FormaConsumo.Aqui) Aviso(c, Rotulos.De(comanda.Consumo));
        }
        if (!string.IsNullOrWhiteSpace(comanda.Cliente)) c.Centro(comanda.Cliente!, Tamanho.Alto, true);
        c.Colunado($"Comanda #{comanda.Id}", Hora(agora));
        c.Texto($"Atendente: {atendente}");
        c.Separador();
        var lista = itens.ToList();
        if (lista.Count > 0)
        {
            c.Texto(!paraCozinha ? "ITENS DA COMANDA:" : soConsumo ? "EM PREPARO:" : "EM PREPARO - ENTREGAR NA NOVA MESA:", negrito: true);
            foreach (var i in lista)
            {
                if (paraCozinha) { ItemCozinha(c, comanda, i); c.Separador(); }
                else c.Texto($"{i.Quantidade}x {i.NomeProduto}" + (i.Pago ? " (pago)" : ""));
            }
            if (!paraCozinha) c.Separador();
        }
        if (!soConsumo) c.Centro($"ENTREGAR EM: {mudanca.Para}", Tamanho.Alto, true);
        return c;
    }

    public static Cupom Cancelamento(Comanda comanda, IEnumerable<ItemComanda> itens, string atendente,
        DateTime agora, int colunas, string? motivo = null)
    {
        var c = new Cupom(colunas);
        Aviso(c, "CANCELADO");
        Cabecalho(c, comanda, agora, atendente);
        c.Texto("NÃO PREPARAR:", negrito: true);
        foreach (var i in itens)
        {
            ItemCozinha(c, comanda, i);
            c.Separador();
        }
        if (!string.IsNullOrWhiteSpace(motivo))
            c.Texto("Motivo: " + motivo);
        return c;
    }

    private static void Conta(Cupom c, Comanda comanda, Configuracao cfg, DateTime agora, string atendente,
        IEnumerable<ItemComanda>? itens = null, bool marcarPagos = false)
    {
        CabecalhoConta(c, comanda, cfg, agora, atendente);
        c.Colunado("QTD ITEM", "VALOR", negrito: true);
        foreach (var grupo in (itens ?? comanda.ItensAtivos)
                     .GroupBy(i => (i.NomeProduto, i.PrecoUnitarioFinal, i.AjusteTroca,
                         Adic: string.Join(", ", i.Adicionais.Select(a => a.Texto)), Pago: marcarPagos && i.Pago)))
        {
            var qtd = grupo.Sum(i => i.Quantidade);
            c.Colunado($"{qtd}x {grupo.Key.NomeProduto}", Moeda.N(grupo.Sum(i => i.Total)));
            if (grupo.Key.Adic.Length > 0)
                c.Texto("+ " + grupo.Key.Adic, recuo: 3);
            if (grupo.Key.AjusteTroca != 0)
                c.Texto($"Troca de ingrediente: {Moeda.N(grupo.Key.AjusteTroca)}" + (qtd > 1 ? " cada" : ""), recuo: 3);
            if (qtd > 1)
                c.Texto($"{Moeda.N(grupo.Key.PrecoUnitarioFinal)} cada", recuo: 3);
            if (grupo.Key.Pago)
                c.Texto("(JÁ PAGO)", recuo: 3);
        }
        c.Separador();
    }

    private static void CabecalhoConta(Cupom c, Comanda comanda, Configuracao cfg, DateTime agora, string atendente)
    {
        c.Centro(cfg.NomeLoja, Tamanho.Alto, true);
        Slogan(c, cfg.Slogan);
        c.Vazia();
        c.Texto(comanda.Identificacao, negrito: true);
        if (comanda.Consumo != FormaConsumo.Aqui) c.Texto(Rotulos.De(comanda.Consumo), negrito: true);
        c.Colunado($"Comanda #{comanda.Id}", Hora(agora));
        c.Texto($"Atendente: {atendente}");
        c.Separador();
    }

    private static void Totais(Cupom c, decimal subtotal, decimal taxa, decimal desconto, decimal total)
    {
        c.Colunado("Subtotal", Moeda.N(subtotal));
        if (taxa > 0) c.Colunado("Taxa de serviço", Moeda.N(taxa));
        if (desconto > 0) c.Colunado("Desconto", "-" + Moeda.N(desconto));
        c.Colunado("TOTAL", Moeda.F(total), negrito: true, tam: Tamanho.Alto);
    }

    /// <summary>Quanto já foi pago em recebimentos parciais e o que sobra.</summary>
    private static void JaPago(Cupom c, Comanda comanda, string rotuloRestante)
    {
        if (comanda.Parciais.Count == 0) return;
        c.Separador();
        foreach (var p in comanda.Parciais.OrderBy(p => p.Numero))
            c.Colunado($"Pago parcial {p.Numero} ({p.RecebidoEm:HH:mm})", "-" + Moeda.N(p.Total));
        c.Colunado(rotuloRestante, Moeda.F(comanda.Restante), negrito: true, tam: Tamanho.Alto);
    }

    private static void Pagamentos(Cupom c, IEnumerable<Pagamento> pagamentos, decimal troco)
    {
        var lista = pagamentos.ToList();
        if (lista.Count == 0) return;
        c.Separador();
        c.Texto("PAGAMENTO", negrito: true);
        foreach (var p in lista) c.Colunado(Rotulos.De(p.Forma), Moeda.N(p.ValorRecebido));
        if (troco > 0) c.Colunado("TROCO", Moeda.F(troco), negrito: true, tam: Tamanho.Alto);
    }

    /// <summary>"DIVIDIDO EM 3: 2 x R$ 33,33 / 1 x R$ 33,34".</summary>
    private static void Divisao(Cupom c, decimal valor, int? pessoas)
    {
        if (pessoas is not > 1) return;
        var partes = TiuDri.Domain.Comum.Divisao.Dividir(valor, pessoas.Value);
        if (partes.Count == 0) return;
        c.Separador();
        c.Centro($"DIVIDIDO POR {pessoas} PESSOAS", negrito: true);
        if (partes.Count == 1)
            c.Colunado("CADA UM", Moeda.F(partes[0].Valor), negrito: true, tam: Tamanho.Alto);
        else
            foreach (var p in partes)
                c.Colunado($"{p.Pessoas} {(p.Pessoas == 1 ? "pessoa paga" : "pessoas pagam")}", Moeda.F(p.Valor), negrito: true);
    }

    /// <summary>
    /// QR Code do Pix com o valor que falta. Conta dividida: um QR por valor diferente
    /// (100,00 por 3 = um QR de 33,33 para 2 pessoas e um de 33,34 para 1).
    /// </summary>
    private static void PixParaPagar(Cupom c, Comanda comanda, Configuracao cfg, decimal valor, int? pessoas)
    {
        if (!cfg.PixAtivo || valor <= 0) return;
        var partes = pessoas is > 1 ? TiuDri.Domain.Comum.Divisao.Dividir(valor, pessoas.Value) : [new ParteDaDivisao(1, valor)];
        if (partes.Count == 0) return;
        var identificacao = $"COMANDA{comanda.Id}";
        c.Separador();
        c.Centro("PAGUE COM PIX", Tamanho.Alto, true);
        foreach (var p in partes)
        {
            var rotulo = pessoas is not > 1 ? "Valor" : partes.Count == 1 ? "Cada um" : p.Pessoas == 1 ? "1 pessoa" : $"{p.Pessoas} pessoas (cada)";
            c.Centro($"{rotulo}: {Moeda.F(p.Valor)}", negrito: true);
            c.QrCode(cfg.PixCopiaECola(p.Valor, identificacao)!);
        }
        c.Centro("Abra o app do banco, Pix > Ler QR Code.");
        c.Centro($"Chave: {cfg.PixChaveParaExibir}");
        c.Centro(cfg.PixNome!);
    }

    /// <summary>Cupom do pagamento com Pix: o valor em destaque e o QR Code para o cliente escanear.</summary>
    public static Cupom CobrancaPix(Comanda comanda, Configuracao cfg, decimal valor, string atendente, DateTime agora, int colunas)
    {
        var c = new Cupom(colunas);
        CabecalhoConta(c, comanda, cfg, agora, atendente);
        c.Centro("PAGAMENTO COM PIX", Tamanho.Alto, true);
        c.Centro(Moeda.F(valor), Tamanho.Grande, true);
        c.QrCode(cfg.PixCopiaECola(valor, $"COMANDA{comanda.Id}")!);
        c.Centro("Abra o app do banco, Pix > Ler QR Code.");
        c.Centro("O valor já vem preenchido.");
        c.Centro($"Chave: {cfg.PixChaveParaExibir}");
        c.Centro(cfg.PixNome!);
        c.Separador();
        c.Centro("NÃO É DOCUMENTO FISCAL");
        return c;
    }

    public static Cupom PreConta(Comanda comanda, Configuracao cfg, string atendente, DateTime agora, int colunas, int? pessoas = null)
    {
        var c = new Cupom(colunas);
        c.Centro("CONFERÊNCIA DE CONTA", negrito: true);
        Conta(c, comanda, cfg, agora, atendente, marcarPagos: true);
        Totais(c, comanda.Subtotal, comanda.TaxaServico, comanda.Desconto, comanda.Total);
        JaPago(c, comanda, "FALTA PAGAR");
        Divisao(c, comanda.Restante, pessoas);
        PixParaPagar(c, comanda, cfg, comanda.Restante, pessoas);
        c.Separador();
        c.Centro("NÃO É DOCUMENTO FISCAL");
        return c;
    }

    public static Cupom Comprovante(Comanda comanda, Configuracao cfg, DateTime agora, int colunas, bool reimpressao = false)
    {
        var c = new Cupom(colunas);
        if (reimpressao) c.Centro("*** 2ª VIA ***", negrito: true);
        Conta(c, comanda, cfg, comanda.FechadaEm ?? agora, comanda.FechadaPor ?? "", marcarPagos: true);
        Totais(c, comanda.Subtotal, comanda.TaxaServico, comanda.Desconto, comanda.Total);
        JaPago(c, comanda, "PAGO NO FECHAMENTO");
        Pagamentos(c, comanda.Pagamentos.Where(p => p.Parcial == null), comanda.Troco);
        Rodape(c, cfg);
        return c;
    }

    /// <summary>Comprovante de quem pagou só os seus itens. Mostra o que ainda falta na comanda.</summary>
    public static Cupom ComprovanteParcial(Comanda comanda, RecebimentoParcial parcial, Configuracao cfg, int colunas)
    {
        var c = new Cupom(colunas);
        c.Centro($"PAGAMENTO PARCIAL #{parcial.Numero}", negrito: true);
        Conta(c, comanda, cfg, parcial.RecebidoEm, parcial.RecebidoPor, comanda.ItensAtivos.Where(i => i.Parcial == parcial.Numero));
        Totais(c, parcial.Subtotal, parcial.TaxaServico, parcial.Desconto, parcial.Total);
        Pagamentos(c, comanda.Pagamentos.Where(p => p.Parcial == parcial.Numero), parcial.Troco);
        c.Separador();
        if (comanda.Status == StatusComanda.Fechada) c.Centro("CONTA QUITADA", negrito: true);
        else c.Colunado("Ainda em aberto na comanda", Moeda.N(comanda.SubtotalEmAberto));
        Rodape(c, cfg);
        return c;
    }

    private static void Rodape(Cupom c, Configuracao cfg)
    {
        c.Separador();
        if (!string.IsNullOrWhiteSpace(cfg.MensagemRodape)) c.Centro(cfg.MensagemRodape!);
        c.Centro("NÃO É DOCUMENTO FISCAL");
    }

    /// <summary>Slogan da casa logo abaixo do nome, como no logo: "· IRMÃO BEM TI VI ·".</summary>
    private static void Slogan(Cupom c, string? slogan)
    {
        if (!string.IsNullOrWhiteSpace(slogan)) c.Centro($"· {slogan.Trim().ToUpper(new System.Globalization.CultureInfo("pt-BR"))} ·", negrito: true);
    }

    public static Cupom Teste(Impressora imp, string nomeLoja, DateTime agora, string? slogan = null)
    {
        var c = new Cupom(imp.Colunas);
        c.Centro(nomeLoja, Tamanho.Grande, true);
        Slogan(c, slogan);
        c.Centro("Teste de impressão", Tamanho.Alto);
        c.Separador();
        c.Texto($"Impressora: {imp.Nome}");
        c.Texto($"Data: {Hora(agora)}");
        c.Texto("Acentos: ação, pão, café, você, À, Ç");
        c.Colunado("Item alinhado", Moeda.N(1234.5m));
        c.Texto(string.Concat(Enumerable.Range(1, imp.Colunas).Select(i => (char)('0' + i % 10))));
        c.Separador();
        c.Centro("Se a régua acima coube em uma linha,");
        c.Centro("a largura está correta.");
        return c;
    }
}
