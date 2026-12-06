using TiuDri.Application.Impressao;
using TiuDri.Domain.Entities;
using TiuDri.Domain.Enums;
using TiuDri.Domain.Impressao;
using TiuDri.Domain.ValueObjects;
using TiuDri.Exception.ExceptionBase;
using TiuDri.UnitTests.Utilitarios;

namespace TiuDri.UnitTests.Domain;

/// <summary>Comer aqui, levar ou retirada: vale para a comanda e cada item pode ser diferente.</summary>
public class FormaConsumoTests
{
    private static readonly DateTime Agora = new(2026, 12, 6, 20, 30, 0);
    private static string Texto(Cupom c) => string.Join("\n", c.Linhas.Select(l => l.Texto));
    private static OpcoesDoItem Opcoes(FormaConsumo? consumo = null) => new(1, null, [], [], 0, false, consumo);

    private static Comanda Balcao(FormaConsumo consumo) =>
        Comanda.Abrir(TipoComanda.Balcao, null, "João", "Ana", Agora, consumo);

    [Fact]
    public void Comanda_abre_para_comer_aqui_e_item_segue_a_comanda()
    {
        var c = Criar.ComandaMesa();
        var item = c.AdicionarItem(Criar.XSalada(), Opcoes(), "Ana", Agora);

        Assert.Equal(FormaConsumo.Aqui, c.Consumo);
        Assert.Null(item.Consumo);
        Assert.Equal(FormaConsumo.Aqui, c.ConsumoDe(item));
    }

    [Fact]
    public void Item_pode_ser_diferente_da_comanda_e_igual_volta_a_seguir()
    {
        var c = Criar.ComandaMesa();
        var item = c.AdicionarItem(Criar.XSalada(), Opcoes(FormaConsumo.Levar), "Ana", Agora);
        c.Salvar();
        Assert.Equal(FormaConsumo.Levar, c.ConsumoDe(item));

        // Editar sem informar mantém; informar o mesmo da comanda volta a seguir a comanda.
        c.EditarItem(item.Id, Criar.XSalada(), new OpcoesDoItem(2, null, null, null));
        Assert.Equal(FormaConsumo.Levar, item.Consumo);
        c.EditarItem(item.Id, Criar.XSalada(), new OpcoesDoItem(2, null, null, null, Consumo: FormaConsumo.Aqui));
        Assert.Null(item.Consumo);
    }

    [Fact]
    public void Mudar_a_comanda_leva_os_itens_que_seguem_e_mantem_as_excecoes()
    {
        var c = Balcao(FormaConsumo.Aqui);
        var segue = c.AdicionarItem(Criar.XSalada(), Opcoes(), "Ana", Agora);
        var levar = c.AdicionarItem(Criar.XSalada(), Opcoes(FormaConsumo.Levar), "Ana", Agora);
        var retirada = c.AdicionarItem(Criar.XSalada(), Opcoes(FormaConsumo.Retirada), "Ana", Agora);

        var mudanca = c.AlterarLocal(TipoComanda.Balcao, null, "João", FormaConsumo.Levar);

        Assert.Equal(new MudancaDeLocal("COMER AQUI", "PARA LEVAR", MudouLugar: false), mudanca);
        Assert.Equal(FormaConsumo.Levar, c.ConsumoDe(segue));
        Assert.Null(levar.Consumo);   // ficou igual à comanda: passa a segui-la
        Assert.Equal(FormaConsumo.Retirada, c.ConsumoDe(retirada));
    }

    [Fact]
    public void Trocar_de_mesa_e_de_forma_juntos_e_troca_de_mesa()
    {
        var c = Criar.ComandaMesa(4);
        Assert.Equal(new MudancaDeLocal("MESA 4", "BALCÃO"), c.AlterarLocal(TipoComanda.Balcao, null, null, FormaConsumo.Levar));
        Assert.Equal(FormaConsumo.Levar, c.Consumo);
    }

    [Fact]
    public void Alterar_sem_informar_a_forma_mantem_a_atual()
    {
        var c = Balcao(FormaConsumo.Retirada);
        Assert.Null(c.AlterarLocal(TipoComanda.Balcao, null, "Maria"));
        Assert.Equal(FormaConsumo.Retirada, c.Consumo);
    }

    [Fact]
    public void Forma_invalida_e_recusada()
    {
        Assert.Throws<RegraDeNegocioException>(() => Balcao((FormaConsumo)9));
        var c = Criar.ComandaMesa();
        Assert.Throws<RegraDeNegocioException>(() => c.AdicionarItem(Criar.XSalada(), Opcoes((FormaConsumo)9), "Ana", Agora));
    }

    [Fact]
    public void Mudar_para_levar_um_item_ja_na_cozinha_gera_alteracao()
    {
        var c = Criar.ComandaMesa();
        var item = c.AdicionarItem(Criar.XSalada(), Opcoes(), "Ana", Agora);
        c.Salvar();
        c.EnviarPendentes(Agora);

        var alteracao = c.EditarItem(item.Id, Criar.XSalada(), new OpcoesDoItem(1, null, null, null, Consumo: FormaConsumo.Levar));

        Assert.True(alteracao.AvisarCozinha);
        var texto = Texto(Documentos.Alteracao(c, alteracao.Antes, alteracao.Depois, "Ana", Agora, 48));
        Assert.Contains(">> PARA LEVAR", texto);
    }

    [Fact]
    public void Cupom_da_cozinha_destaca_a_comanda_e_o_item_diferente()
    {
        var c = Balcao(FormaConsumo.Retirada);
        c.AdicionarItem(Criar.XSalada(), Opcoes(), "Ana", Agora);
        c.AdicionarItem(Criar.XSalada(), Opcoes(FormaConsumo.Aqui), "Ana", Agora);
        c.Salvar();

        var texto = Texto(Documentos.PedidoCozinha(c, c.ItensPendentes, "Ana", Agora, 48));

        Assert.Contains("RETIRADA", texto);
        // Só o item que é diferente da comanda leva a marcação.
        Assert.Single(texto.Split('\n'), l => l.Contains(">> COMER AQUI"));
        Assert.DoesNotContain(">> RETIRADA", texto);
    }

    [Fact]
    public void Mesa_para_comer_aqui_nao_ganha_marcacao()
    {
        var c = Criar.ComandaMesa();
        c.AdicionarItem(Criar.XSalada(), Opcoes(), "Ana", Agora);
        c.Salvar();
        var texto = Texto(Documentos.PedidoCozinha(c, c.ItensPendentes, "Ana", Agora, 48));
        Assert.DoesNotContain("LEVAR", texto);
        Assert.DoesNotContain(">>", texto);
    }

    [Fact]
    public void Mudar_so_a_forma_com_item_em_preparo_avisa_so_a_cozinha()
    {
        var c = Criar.ComandaMesa(4);
        c.AdicionarItem(Criar.XSalada(), Opcoes(), "Ana", Agora);
        c.Salvar();
        c.EnviarPendentes(Agora);
        var servico = new ServicoFalso { Impressoras = { [TipoDocumento.TrocaDeMesa] = 2 } };

        var mudanca = c.AlterarLocal(TipoComanda.Mesa, 4, c.Cliente, FormaConsumo.Levar)!;
        new ImpressorDeComanda(servico, null!, new UsuarioFalso(), new RelogioFalso()).TrocaDeMesa(c, mudanca).Wait();

        var (tipo, cupom) = Assert.Single(servico.Impressos);
        Assert.Equal(TipoDocumento.AlteracaoCancelamento, tipo);
        var texto = Texto(cupom);
        Assert.Contains("ALTERAÇÃO", texto);
        Assert.DoesNotContain("MUDOU DE MESA", texto);
        Assert.Contains("ERA: COMER AQUI", texto);
        Assert.Contains("AGORA: PARA LEVAR", texto);
        Assert.DoesNotContain("ENTREGAR EM", texto);
    }
}
