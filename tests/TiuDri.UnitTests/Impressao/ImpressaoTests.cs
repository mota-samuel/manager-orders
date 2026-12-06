using System.Text;
using TiuDri.Application.Impressao;
using TiuDri.Domain.Entities;
using TiuDri.Domain.Enums;
using TiuDri.Domain.Impressao;
using TiuDri.Domain.ValueObjects;
using TiuDri.Infrastructure.Impressao;
using TiuDri.UnitTests.Utilitarios;

namespace TiuDri.UnitTests.Impressao;

public class ImpressaoTests
{
    [Fact]
    public void Quebra_texto_sem_passar_da_largura()
    {
        var linhas = Cupom.Quebrar("X-Tudo com bacon ovo e queijo extra bem passado", 16).ToList();
        Assert.All(linhas, l => Assert.True(l.Length <= 16));
        Assert.Equal("X-Tudo com bacon ovo e queijo extra bem passado", string.Join(" ", linhas));
    }

    [Fact]
    public void Colunado_alinha_valor_a_direita()
    {
        var l = Assert.Single(new Cupom(48).Colunado("2x X-Burguer", "37,00").Linhas);
        Assert.Equal(48, l.Texto.Length);
        Assert.EndsWith("37,00", l.Texto);
    }

    [Fact]
    public void Texto_grande_usa_metade_das_colunas() =>
        Assert.Equal(2, new Cupom(48).Texto(new string('A', 30), tam: Tamanho.Grande).Linhas.Count);

    [Fact]
    public void EscPos_inicializa_usa_pc860_e_corta()
    {
        var bytes = EscPos.Gerar(new Cupom(48).Texto("Pão"), removerAcentos: false, cortar: true);
        Assert.Equal(new byte[] { 0x1B, (byte)'@', 0x1B, (byte)'t', 3 }, bytes[..5]);
        Assert.Equal(new byte[] { 0x1D, (byte)'V', 66, 3 }, bytes[^4..]);
        var pao = Encoding.GetEncoding(860).GetBytes("Pão");
        Assert.True(bytes.AsSpan().IndexOf(pao) >= 0);
    }

    [Fact]
    public void Remove_acentos() => Assert.Equal("Acao pao cafe", Cupom.SemAcentos("Ação pão café"));

    [Fact]
    public void Pedido_da_cozinha_mostra_retiradas_adicionais_e_observacao()
    {
        var comanda = Criar.ComandaMesa(4);
        var item = comanda.AdicionarItem(Criar.XSalada(), new OpcoesDoItem(2, "bem passado", [1], [1]), "Ana", DateTime.Now);
        var texto = Documentos.PedidoCozinha(comanda, [item], "Ana", new DateTime(2026, 12, 6, 20, 0, 0), 48).ParaTexto();
        Assert.Contains("2x X-SALADA", texto);
        Assert.Contains("SEM: Cebola", texto);
        Assert.Contains("COM: +Bacon", texto);
        Assert.Contains("OBS: bem passado", texto);
        Assert.Contains("M E S A   4", texto);
    }

    [Fact]
    public void Comprovante_mostra_pagamentos_troco_e_aviso_nao_fiscal()
    {
        var c = Criar.ComandaMesa();
        c.AdicionarItem(Criar.XSalada(), new OpcoesDoItem(1, null, [], []), "Ana", DateTime.Now);
        c.Salvar().EnviarPendentes(DateTime.Now);
        c.Fechar(0, 0, [new PagamentoInformado(FormaPagamento.Pix, 10), new PagamentoInformado(FormaPagamento.Dinheiro, 20)], "Ana", DateTime.Now);

        var texto = Documentos.Comprovante(c, Configuracao.Padrao(), DateTime.Now, 48).ParaTexto();
        Assert.Contains("Pix", texto);
        Assert.Contains("TROCO", texto);
        Assert.Contains("R$ 10,10", texto);
        Assert.Contains("NÃO É DOCUMENTO FISCAL", texto);
    }

    [Fact]
    public void Conta_mostra_o_ajuste_da_troca()
    {
        var c = Criar.ComandaMesa();
        c.AdicionarItem(Criar.XSalada(), new OpcoesDoItem(1, null, [1], [1], -4m), "Ana", new DateTime(2026, 12, 6, 20, 0, 0));
        var texto = string.Join("\n", Documentos.PreConta(c, Configuracao.Padrao(), "Ana", new DateTime(2026, 12, 6, 21, 0, 0), 48)
            .Linhas.Select(l => l.Texto));
        Assert.Contains("Troca de ingrediente: -4,00", texto);
        Assert.Contains("19,90", texto);
    }

    [Fact]
    public void Cabecalho_da_conta_traz_o_slogan_abaixo_do_nome()
    {
        var c = Criar.ComandaMesa();
        c.AdicionarItem(Criar.Refrigerante(), new OpcoesDoItem(1, null, [], []), "Ana", new DateTime(2026, 12, 6, 20, 0, 0));
        var linhas = Documentos.PreConta(c, Configuracao.Padrao(), "Ana", new DateTime(2026, 12, 6, 21, 0, 0), 48)
            .Linhas.Select(l => l.Texto.Trim()).ToList();
        var nome = linhas.IndexOf("Tiu Dri Lanches");
        Assert.True(nome >= 0);
        Assert.Equal("· IRMÃO BEM TI VI ·", linhas[nome + 1]);
    }

    [Fact]
    public void Ponto_do_slogan_sai_na_pagina_de_codigo_da_impressora()
    {
        var bytes = EscPos.Gerar(new Cupom(48).Centro("· IRMÃO ·"), removerAcentos: false, cortar: false);
        Assert.Contains((byte)0xFA, bytes); // "·" na PC860
        Assert.DoesNotContain((byte)'?', bytes);
    }
}
