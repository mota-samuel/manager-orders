using TiuDri.Domain.Comum;
using TiuDri.Domain.Entities;
using TiuDri.Domain.Enums;
using TiuDri.Domain.ValueObjects;
using TiuDri.Exception;
using TiuDri.Exception.ExceptionBase;
using TiuDri.UnitTests.Utilitarios;

namespace TiuDri.UnitTests.Domain;

/// <summary>QR Code na mesa: código de cada mesa, código da equipe e chamados.</summary>
public class PedidoPeloCelularTests
{
    private static readonly DateTime Agora = new(2026, 12, 6, 21, 0, 0);

    private static Configuracao Ligada()
    {
        var cfg = Configuracao.Padrao();
        cfg.AtualizarPedidoPeloCelular(true, "2580", "TiuDri", "lanche123", null);
        return cfg;
    }

    [Fact]
    public void Codigo_da_mesa_so_vale_para_aquela_mesa()
    {
        var cfg = Ligada();
        var token4 = TokenMesa.Gerar(cfg.ChaveQrCode!, 4);
        Assert.Equal(12, token4.Length);
        Assert.True(cfg.MesaValida(4, token4));
        Assert.True(cfg.MesaValida(4, token4.ToUpperInvariant()));
        Assert.False(cfg.MesaValida(5, token4));
        Assert.False(cfg.MesaValida(4, "000000000000"));
        Assert.False(cfg.MesaValida(4, null));
        Assert.False(cfg.MesaValida(99, TokenMesa.Gerar(cfg.ChaveQrCode!, 99)));   // mesa que não existe
    }

    [Fact]
    public void Gerar_novos_codigos_invalida_cartoes_antigos()
    {
        var cfg = Ligada();
        var antigo = TokenMesa.Gerar(cfg.ChaveQrCode!, 1);
        cfg.GerarNovosQrCodes();
        Assert.False(cfg.MesaValida(1, antigo));
        Assert.True(cfg.MesaValida(1, TokenMesa.Gerar(cfg.ChaveQrCode!, 1)));
    }

    [Fact]
    public void Desligado_nenhum_qr_funciona()
    {
        var cfg = Ligada();
        var token = TokenMesa.Gerar(cfg.ChaveQrCode!, 1);
        cfg.AtualizarPedidoPeloCelular(false, "2580", null, null, null);
        Assert.False(cfg.MesaValida(1, token));
    }

    [Fact]
    public void Ligar_exige_codigo_da_equipe_valido()
    {
        var cfg = Configuracao.Padrao();
        Assert.Equal(MensagensDeErro.CODIGO_EQUIPE_OBRIGATORIO,
            Assert.Throws<RegraDeNegocioException>(() => cfg.AtualizarPedidoPeloCelular(true, " ", null, null, null)).Message);
        Assert.Equal(MensagensDeErro.CODIGO_EQUIPE_INVALIDO,
            Assert.Throws<RegraDeNegocioException>(() => cfg.AtualizarPedidoPeloCelular(true, "12a4", null, null, null)).Message);
        Assert.Equal(MensagensDeErro.ENDERECO_CARDAPIO_INVALIDO,
            Assert.Throws<RegraDeNegocioException>(() => cfg.AtualizarPedidoPeloCelular(true, "1234", null, null, "192.168.0.10")).Message);

        cfg.AtualizarPedidoPeloCelular(true, "1234", null, null, "http://192.168.0.10:5000/");
        Assert.Equal("http://192.168.0.10:5000", cfg.EnderecoCardapio);
        Assert.True(cfg.CodigoEquipeConfere("1234"));
        Assert.False(cfg.CodigoEquipeConfere("4321"));
        Assert.False(cfg.CodigoEquipeConfere(null));
        Assert.True(Configuracao.Padrao().CodigoEquipeConfere(null));   // sem código definido, cadastro livre
    }

    [Fact]
    public void Item_do_cliente_fica_aguardando_conferencia_ate_ser_enviado()
    {
        var c = Criar.ComandaMesa();
        c.AdicionarItem(Criar.XSalada(), new OpcoesDoItem(2, null, null, null), "Marcos (celular)", Agora, peloCliente: true);
        c.AdicionarItem(Criar.Refrigerante(), new OpcoesDoItem(1, null, null, null), "Ana", Agora);
        c.Salvar();
        Assert.Single(c.ItensDoClienteAConferir);

        c.EnviarPendentes(Agora);
        Assert.Empty(c.ItensDoClienteAConferir);
        Assert.True(c.Itens.First().PeloCliente);
    }

    [Fact]
    public void Chamado_atendido_sai_da_lista()
    {
        var ch = new Chamado(4, TipoChamado.Conta, Agora);
        Assert.True(ch.Pendente);
        ch.Atender("Ana", Agora.AddMinutes(1));
        ch.Atender("Bia", Agora.AddMinutes(2));
        Assert.False(ch.Pendente);
        Assert.Equal("Ana", ch.AtendidoPor);
    }
}
