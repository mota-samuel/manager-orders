using TiuDri.Application.Impressao;
using TiuDri.Communication.Enums;
using TiuDri.Communication.Responses;
using TiuDri.Domain.Entities;
using TiuDri.Domain.Impressao;
using TiuDri.Domain.Repositories;
using TiuDri.Domain.Services.Relogio;
using TiuDri.Domain.Services.UsuarioLogado;
using TiuDri.Domain.ValueObjects;
using TiuDri.UnitTests.Utilitarios;
using TipoDocumento = TiuDri.Domain.Enums.TipoDocumento;

namespace TiuDri.UnitTests.Impressao;

/// <summary>Bebida: o cliente escolhe receber agora (cupom próprio) ou junto com o lanche (no cupom da cozinha).</summary>
public class BebidasTests
{
    private static readonly DateTime Agora = new(2026, 12, 6, 20, 0, 0);

    private static Produto Coca()
    {
        var p = new Produto("Coca-Cola lata", null, 6m, 2, true).ComId(20);
        typeof(Produto).GetProperty(nameof(Produto.Categoria))!.SetValue(p, new Categoria("Bebidas", 9, true, bebida: true).ComId(2));
        return p;
    }

    private static OpcoesDoItem Opcoes(int qtd = 1, bool? agora = null) => new(qtd, null, [], [], EntregarAgora: agora);

    [Fact]
    public void Entregar_agora_so_vale_para_bebida()
    {
        var c = Criar.ComandaMesa();
        var coca = c.AdicionarItem(Coca(), Opcoes(agora: true), "Ana", Agora);
        var lanche = c.AdicionarItem(Criar.XSalada(), Opcoes(agora: true), "Ana", Agora);
        Assert.True(coca.Bebida);
        Assert.True(coca.EntregarAgora);
        Assert.False(lanche.Bebida);
        Assert.False(lanche.EntregarAgora);
    }

    [Fact]
    public void Na_edicao_nulo_mantem_a_escolha()
    {
        var c = Criar.ComandaMesa();
        var coca = c.AdicionarItem(Coca(), Opcoes(agora: true), "Ana", Agora);
        c.Salvar();
        c.EditarItem(coca.Id, Coca(), Opcoes(qtd: 2));
        Assert.True(coca.EntregarAgora);
        c.EditarItem(coca.Id, Coca(), Opcoes(agora: false));
        Assert.False(coca.EntregarAgora);
    }

    [Fact]
    public void Envio_separa_bebidas_de_agora_e_poe_as_outras_no_fim_do_cupom_da_cozinha()
    {
        var c = Criar.ComandaMesa(5);
        c.AdicionarItem(Criar.XSalada(), Opcoes(), "Ana", Agora);
        c.AdicionarItem(Coca(), Opcoes(qtd: 2, agora: true), "Ana", Agora);
        c.AdicionarItem(new Produto("Guaraná 2 L", null, 16m, 2, true).ComId(21).ComCategoria(new Categoria("Bebidas", 9, true, true)), Opcoes(agora: false), "Ana", Agora);
        c.Salvar();
        var enviados = c.EnviarPendentes(Agora);

        var servico = new ServicoFalso();
        var r = new ImpressorDeComanda(servico, null!, new UsuarioFalso(), new RelogioFalso()).Pedido(c, enviados).Result;

        Assert.Equal(StatusImpressao.Impresso, r.Status);
        Assert.Equal([TipoDocumento.PedidoBebidas, TipoDocumento.PedidoCozinha], servico.Impressos.Select(x => x.Tipo));

        var bebidas = Texto(servico.Impressos[0].Cupom);
        Assert.Contains("BEBIDAS", bebidas);
        Assert.Contains("ENTREGAR AGORA", bebidas);
        Assert.Contains("MESA 5", bebidas);
        Assert.Contains("2x COCA-COLA LATA", bebidas);
        Assert.DoesNotContain("X-SALADA", bebidas);

        var cozinha = Texto(servico.Impressos[1].Cupom);
        Assert.Contains("X-SALADA", cozinha);
        Assert.DoesNotContain("COCA", cozinha);
        Assert.True(cozinha.IndexOf("X-SALADA") < cozinha.IndexOf("BEBIDAS - JUNTO COM O LANCHE"));
        Assert.True(cozinha.IndexOf("BEBIDAS - JUNTO COM O LANCHE") < cozinha.IndexOf("GUARANÁ 2 L"));
    }

    [Fact]
    public void So_bebida_de_agora_nao_imprime_cupom_vazio_na_cozinha()
    {
        var c = Criar.ComandaMesa();
        c.AdicionarItem(Coca(), Opcoes(agora: true), "Ana", Agora);
        c.Salvar();
        var servico = new ServicoFalso();
        new ImpressorDeComanda(servico, null!, new UsuarioFalso(), new RelogioFalso()).Pedido(c, c.EnviarPendentes(Agora)).Wait();
        Assert.Equal([TipoDocumento.PedidoBebidas], servico.Impressos.Select(x => x.Tipo));
    }

    private static string Texto(Cupom c) => string.Join("\n", c.Linhas.Select(l => l.Texto));

    private class ServicoFalso : IServicoImpressao
    {
        public List<(TipoDocumento Tipo, Cupom Cupom)> Impressos { get; } = [];
        public Task<int> ColunasPara(TipoDocumento tipo) => Task.FromResult(48);
        public Task<ResponseImpressaoJson> Imprimir(TipoDocumento tipo, Cupom cupom)
        {
            Impressos.Add((tipo, cupom));
            return Task.FromResult(new ResponseImpressaoJson(StatusImpressao.Impresso, "Impresso em Teste."));
        }
        public Task<ResponseImpressaoJson> ImprimirEm(Impressora impressora, Cupom cupom, string nomeDocumento) => throw new NotImplementedException();
    }

    private class UsuarioFalso : IUsuarioLogado { public Dispositivo Obter() => Dispositivo.Registrar("Ana", "token", null, null, BebidasTests.Agora); }
    private class RelogioFalso : IRelogio { public DateTime Agora => BebidasTests.Agora; }
}
