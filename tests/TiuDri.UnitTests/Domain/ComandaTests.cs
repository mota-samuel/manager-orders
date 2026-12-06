using TiuDri.Domain.Entities;
using TiuDri.Domain.Enums;
using TiuDri.Domain.ValueObjects;
using TiuDri.Exception.ExceptionBase;
using TiuDri.UnitTests.Utilitarios;

namespace TiuDri.UnitTests.Domain;

public class ComandaTests
{
    private static readonly DateTime Agora = new(2026, 12, 6, 20, 30, 0);
    private static OpcoesDoItem Opcoes(int qtd = 1, int[]? sem = null, int[]? com = null, string? obs = null) =>
        new(qtd, obs, sem ?? [], com ?? []);

    [Fact]
    public void Item_copia_nome_e_preco_e_soma_adicionais()
    {
        var c = Criar.ComandaMesa();
        var item = c.AdicionarItem(Criar.XSalada(), Opcoes(2, sem: [1], com: [1], obs: "bem passado"), "Ana", Agora);

        Assert.Equal("X-Salada", item.NomeProduto);
        Assert.Equal(["Cebola"], item.SemIngredientes);
        Assert.Equal(47.80m, item.Total);
        Assert.Equal(StatusItem.Pendente, item.Status);
        Assert.Equal(47.80m, c.Total);
    }

    [Fact]
    public void Nao_aceita_ingrediente_ou_adicional_de_outro_produto()
    {
        var c = Criar.ComandaMesa();
        Assert.Throws<RegraDeNegocioException>(() => c.AdicionarItem(Criar.XSalada(), Opcoes(sem: [99]), "Ana", Agora));
        Assert.Throws<RegraDeNegocioException>(() => c.AdicionarItem(Criar.Refrigerante(), Opcoes(com: [1]), "Ana", Agora));
    }

    [Fact]
    public void Nao_aceita_produto_inativo_nem_quantidade_invalida()
    {
        var inativo = new Produto("Velho", null, 5, 1, false).ComId(30);
        var c = Criar.ComandaMesa();
        Assert.Throws<RegraDeNegocioException>(() => c.AdicionarItem(inativo, Opcoes(), "Ana", Agora));
        Assert.Throws<RegraDeNegocioException>(() => c.AdicionarItem(Criar.Refrigerante(), Opcoes(0), "Ana", Agora));
    }

    [Fact]
    public void Envia_so_os_itens_novos()
    {
        var c = Criar.ComandaMesa();
        c.AdicionarItem(Criar.XSalada(), Opcoes(), "Ana", Agora);
        c.Salvar();
        Assert.Single(c.EnviarPendentes(Agora));

        c.AdicionarItem(Criar.Refrigerante(), Opcoes(), "Ana", Agora);
        c.Salvar();
        var segundo = c.EnviarPendentes(Agora);
        Assert.Equal("Coca lata", Assert.Single(segundo).NomeProduto);
        Assert.Throws<RegraDeNegocioException>(() => c.EnviarPendentes(Agora));
    }

    [Fact]
    public void Editar_item_ja_na_cozinha_pede_aviso_so_se_mudou()
    {
        var c = Criar.ComandaMesa();
        var produto = Criar.XSalada();
        var item = c.AdicionarItem(produto, Opcoes(2), "Ana", Agora);
        c.Salvar().EnviarPendentes(Agora);

        var semMudanca = c.EditarItem(item.Id, produto, Opcoes(2));
        Assert.False(semMudanca.AvisarCozinha);

        var alteracao = c.EditarItem(item.Id, produto, Opcoes(1, sem: [2]));
        Assert.True(alteracao.AvisarCozinha);
        Assert.Equal(2, alteracao.Antes.Quantidade);
        Assert.Equal(1, alteracao.Depois.Quantidade);
        Assert.Equal(["Tomate"], alteracao.Depois.SemIngredientes);
    }

    [Fact]
    public void Edicao_com_listas_nulas_mantem_retiradas_e_adicionais()
    {
        var c = Criar.ComandaMesa();
        var produto = Criar.XSalada();
        var item = c.AdicionarItem(produto, Opcoes(1, sem: [1], com: [1]), "Ana", Agora);
        c.Salvar();
        c.EditarItem(item.Id, produto, new OpcoesDoItem(3, null, null, null));
        Assert.Equal(["Cebola"], item.SemIngredientes);
        Assert.Single(item.Adicionais);
        Assert.Equal(3, item.Quantidade);
    }

    [Fact]
    public void Remover_item_pendente_apaga_e_enviado_cancela()
    {
        var c = Criar.ComandaMesa();
        var enviado = c.AdicionarItem(Criar.XSalada(), Opcoes(), "Ana", Agora);
        c.Salvar().EnviarPendentes(Agora);
        var pendente = c.AdicionarItem(Criar.Refrigerante(), Opcoes(), "Ana", Agora);
        c.Salvar();

        Assert.False(c.RemoverItem(pendente.Id, "Ana", Agora).AvisarCozinha);
        Assert.DoesNotContain(pendente, c.Itens);

        Assert.True(c.RemoverItem(enviado.Id, "Ana", Agora).AvisarCozinha);
        Assert.Equal(StatusItem.Cancelado, enviado.Status);
        Assert.Equal(0m, c.Total);
    }

    [Fact]
    public void Nao_fecha_com_itens_nao_enviados()
    {
        var c = Criar.ComandaMesa();
        c.AdicionarItem(Criar.Refrigerante(), Opcoes(), "Ana", Agora);
        Assert.Throws<RegraDeNegocioException>(() =>
            c.Fechar(0, 0, [new PagamentoInformado(FormaPagamento.Dinheiro, 10)], "Ana", Agora));
    }

    [Fact]
    public void Fecha_com_desconto_taxa_e_troco()
    {
        var c = Criar.ComandaMesa();
        c.AdicionarItem(Criar.XSalada(), Opcoes(), "Ana", Agora);
        c.Salvar().EnviarPendentes(Agora);

        c.Fechar(desconto: 1.90m, taxaServico: 2m, [new PagamentoInformado(FormaPagamento.Dinheiro, 50)], "Ana", Agora);

        Assert.Equal(StatusComanda.Fechada, c.Status);
        Assert.Equal(20m, c.Total);
        Assert.Equal(30m, c.Troco);
        Assert.Throws<RegraDeNegocioException>(() => c.AdicionarItem(Criar.Refrigerante(), Opcoes(), "Ana", Agora));
    }

    [Fact]
    public void Pagamento_insuficiente_nao_fecha()
    {
        var c = Criar.ComandaMesa();
        c.AdicionarItem(Criar.XSalada(), Opcoes(), "Ana", Agora);
        c.Salvar().EnviarPendentes(Agora);
        Assert.Throws<RegraDeNegocioException>(() =>
            c.Fechar(0, 0, [new PagamentoInformado(FormaPagamento.Pix, 5)], "Ana", Agora));
        Assert.Equal(StatusComanda.Aberta, c.Status);
    }

    [Fact]
    public void Cancelar_devolve_o_que_estava_na_cozinha()
    {
        var c = Criar.ComandaMesa();
        c.AdicionarItem(Criar.XSalada(), Opcoes(), "Ana", Agora);
        c.Salvar().EnviarPendentes(Agora);
        c.AdicionarItem(Criar.Refrigerante(), Opcoes(), "Ana", Agora);

        var naCozinha = c.Cancelar("cliente desistiu", "Ana", Agora);

        Assert.Equal("X-Salada", Assert.Single(naCozinha).NomeProduto);
        Assert.Equal(StatusComanda.Cancelada, c.Status);
        Assert.All(c.Itens, i => Assert.Equal(StatusItem.Cancelado, i.Status));
    }

    [Fact]
    public void Identificacao_da_comanda()
    {
        Assert.Equal("Mesa 3 - João", Criar.ComandaMesa().Identificacao);
        Assert.Equal("Balcão", Comanda.Abrir(TipoComanda.Balcao, 5, null, "Ana", Agora).Identificacao);
    }

    [Fact]
    public void Configuracao_valida_mesa_e_nao_reduz_mesas_em_uso()
    {
        var cfg = Configuracao.Padrao();
        Assert.Throws<RegraDeNegocioException>(() => cfg.ValidarLocal(TipoComanda.Mesa, 11));
        cfg.ValidarLocal(TipoComanda.Balcao, null);
        Assert.Throws<RegraDeNegocioException>(() => cfg.Atualizar("Tiu Dri", 4, 0, null, maiorMesaEmUso: 7, slogan: null));
    }

    [Fact]
    public void Vazia_so_sem_itens_e_ultimo_envio_e_o_mais_recente()
    {
        var c = Criar.ComandaMesa();
        Assert.True(c.Vazia);
        Assert.Null(c.UltimoEnvioEm);

        c.AdicionarItem(Criar.Refrigerante(), Opcoes(), "Ana", Agora);
        Assert.False(c.Vazia);
        c.EnviarPendentes(Agora);
        c.AdicionarItem(Criar.Refrigerante(), Opcoes(), "Ana", Agora.AddMinutes(10));
        Assert.Equal(Agora, c.UltimoEnvioEm);   // item pendente não conta
        c.EnviarPendentes(Agora.AddMinutes(12));
        Assert.Equal(Agora.AddMinutes(12), c.UltimoEnvioEm);
    }
}
