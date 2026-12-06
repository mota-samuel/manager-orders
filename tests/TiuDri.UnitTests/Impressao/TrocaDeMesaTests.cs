using TiuDri.Application.Impressao;
using TiuDri.Domain.Entities;
using TiuDri.Domain.Enums;
using TiuDri.Domain.Impressao;
using TiuDri.Domain.ValueObjects;
using TiuDri.UnitTests.Utilitarios;

namespace TiuDri.UnitTests.Impressao;

/// <summary>Cliente mudou de mesa: a cozinha (se há o que preparar) e o balcão são avisados.</summary>
public class TrocaDeMesaTests
{
    private static readonly DateTime Agora = new(2026, 12, 6, 20, 30, 0);
    private static string Texto(Cupom c) => string.Join("\n", c.Linhas.Select(l => l.Texto));

    private static Comanda ComLancheNaCozinha()
    {
        var c = Criar.ComandaMesa(4);
        c.AdicionarItem(Criar.XSalada(), new OpcoesDoItem(1, "bem passado", [1], null), "Ana", Agora);
        c.Salvar();
        c.EnviarPendentes(Agora);
        return c;
    }

    private static List<(TipoDocumento Tipo, Cupom Cupom)> Trocar(Comanda c, TipoComanda tipo, int? mesa, ServicoFalso? servico = null)
    {
        servico ??= new ServicoFalso { Impressoras = { [TipoDocumento.TrocaDeMesa] = 2 } };
        var mudanca = c.AlterarLocal(tipo, mesa, c.Cliente);
        Assert.NotNull(mudanca);
        new ImpressorDeComanda(servico, null!, new UsuarioFalso(), new RelogioFalso()).TrocaDeMesa(c, mudanca!).Wait();
        return servico.Impressos;
    }

    [Fact]
    public void Mudar_so_o_nome_nao_e_troca_de_mesa()
    {
        var c = ComLancheNaCozinha();
        Assert.Null(c.AlterarLocal(TipoComanda.Mesa, 4, "Outro nome"));
        Assert.Equal(new MudancaDeLocal("MESA 4", "MESA 7"), c.AlterarLocal(TipoComanda.Mesa, 7, null));
        Assert.Equal(new MudancaDeLocal("MESA 7", "BALCÃO"), c.AlterarLocal(TipoComanda.Balcao, null, null));
    }

    [Fact]
    public void Com_itens_em_preparo_avisa_cozinha_e_balcao()
    {
        var impressos = Trocar(ComLancheNaCozinha(), TipoComanda.Mesa, 7);

        Assert.Equal([TipoDocumento.AlteracaoCancelamento, TipoDocumento.TrocaDeMesa], impressos.Select(i => i.Tipo));
        var cozinha = Texto(impressos[0].Cupom);
        Assert.Contains("MUDOU DE MESA", cozinha);
        Assert.Contains("DE: MESA 4", cozinha);
        Assert.Contains("PARA: MESA 7", cozinha);
        Assert.Contains("1x X-SALADA", cozinha);
        Assert.Contains("SEM: Cebola", cozinha, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("ENTREGAR EM: MESA 7", cozinha);
        Assert.Contains("ITENS DA COMANDA", Texto(impressos[1].Cupom));
    }

    [Fact]
    public void Sem_nada_em_preparo_so_o_balcao_e_avisado()
    {
        var c = Criar.ComandaMesa(4);
        c.AdicionarItem(Criar.Refrigerante(), new OpcoesDoItem(1, null, null, null), "Ana", Agora);   // não enviado
        Assert.Equal([TipoDocumento.TrocaDeMesa], Trocar(c, TipoComanda.Mesa, 2).Select(i => i.Tipo));
    }

    [Fact]
    public void Cozinha_e_balcao_na_mesma_impressora_sai_um_cupom_so()
    {
        var impressos = Trocar(ComLancheNaCozinha(), TipoComanda.Balcao, null, new ServicoFalso());
        var unico = Assert.Single(impressos);
        Assert.Equal(TipoDocumento.AlteracaoCancelamento, unico.Tipo);
        Assert.Contains("PARA: BALCÃO", Texto(unico.Cupom));
    }

    [Fact]
    public void Aviso_cabe_no_papel_de_58mm()
    {
        var c = ComLancheNaCozinha();
        var cupom = Documentos.TrocaDeMesa(c, c.AlterarLocal(TipoComanda.Mesa, 10, null)!, c.ItensEnviados, true, "Ana", Agora, 32);
        Assert.All(cupom.Linhas, l => Assert.True(l.Texto.Length <= (l.Tamanho == TiuDri.Domain.Impressao.Tamanho.Grande ? 16 : 32), l.Texto));
    }
}
