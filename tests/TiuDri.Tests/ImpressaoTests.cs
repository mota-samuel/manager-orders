using System.Text;
using TiuDri.Web.Domain;
using TiuDri.Web.Impressao;
using Xunit;

namespace TiuDri.Tests;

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
        var c = new Cupom(48).Colunado("2x X-Burguer", "37,00");
        var l = Assert.Single(c.Linhas);
        Assert.Equal(48, l.Texto.Length);
        Assert.EndsWith("37,00", l.Texto);
    }

    [Fact]
    public void Texto_grande_usa_metade_das_colunas()
    {
        var c = new Cupom(48).Texto(new string('A', 30), tam: Tamanho.Grande);
        Assert.Equal(2, c.Linhas.Count); // 24 + 6
    }

    [Fact]
    public void EscPos_inicializa_usa_pc860_e_corta()
    {
        var bytes = EscPos.Gerar(new Cupom(48).Texto("Pão"), removerAcentos: false, cortar: true);
        Assert.Equal(new byte[] { 0x1B, (byte)'@', 0x1B, (byte)'t', 3 }, bytes[..5]);
        Assert.Equal(new byte[] { 0x1D, (byte)'V', 66, 3 }, bytes[^4..]);
        var pao = Encoding.GetEncoding(860).GetBytes("Pão");
        Assert.True(Contem(bytes, pao));
    }

    [Fact]
    public void Remove_acentos_quando_configurado()
    {
        Assert.Equal("Acao pao cafe", Cupom.SemAcentos("Ação pão café"));
    }

    [Fact]
    public void Pedido_da_cozinha_mostra_retiradas_adicionais_e_observacao()
    {
        var comanda = new Comanda { Id = 7, Tipo = TipoComanda.Mesa, Mesa = 4, Cliente = "Maria" };
        var item = new ItemComanda
        {
            NomeProduto = "X-Salada", Quantidade = 2, Observacao = "bem passado",
            SemIngredientes = ["Cebola"], Adicionais = [new ItemAdicional { Nome = "Bacon", Preco = 4 }],
        };
        var texto = Documentos.PedidoCozinha(comanda, [item], "Ana", new DateTime(2026, 12, 6, 20, 0, 0), 48).ParaTexto();
        Assert.Contains("2x X-SALADA", texto);
        Assert.Contains("SEM: Cebola", texto);
        Assert.Contains("COM: +Bacon", texto);
        Assert.Contains("OBS: bem passado", texto);
        Assert.Contains("Maria", texto);
        Assert.Contains("Comanda #7", texto);
    }

    private static bool Contem(byte[] dados, byte[] trecho)
    {
        for (var i = 0; i <= dados.Length - trecho.Length; i++)
            if (dados.AsSpan(i, trecho.Length).SequenceEqual(trecho)) return true;
        return false;
    }
}
