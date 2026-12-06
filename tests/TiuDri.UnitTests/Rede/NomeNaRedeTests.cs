using System.Net;
using TiuDri.Application.UseCases.Mesas;
using TiuDri.Domain.Entities;
using TiuDri.Domain.Services.Mesas;
using TiuDri.Infrastructure.Rede;

namespace TiuDri.UnitTests.Rede;

public class NomeNaRedeTests
{
    private static readonly IPAddress Pc = IPAddress.Parse("192.168.0.10");

    [Fact]
    public void Responde_pergunta_pelo_nome_com_o_ip_do_computador()
    {
        var pergunta = MensagemMdns.PerguntaPor(MensagemMdns.Consulta("TiuDri.local", id: 7), "tiudri.local");
        Assert.NotNull(pergunta);
        Assert.False(pergunta.QuerUnicast);

        var resposta = MensagemMdns.Resposta("tiudri.local", Pc);
        Assert.Equal(Pc, MensagemMdns.IpDaResposta(resposta));
        Assert.Equal(0x84, resposta[2]);   // é resposta com autoridade

        var legada = MensagemMdns.Resposta("tiudri.local", Pc, pergunta.Id, legado: true, pergunta.Original);
        Assert.Equal(7, legada[0] << 8 | legada[1]);   // repete o id de quem perguntou
        Assert.Equal(Pc, MensagemMdns.IpDaResposta(legada));
    }

    [Fact]
    public void Ignora_outros_nomes_respostas_e_lixo()
    {
        Assert.Null(MensagemMdns.PerguntaPor(MensagemMdns.Consulta("impressora.local"), "tiudri.local"));
        Assert.Null(MensagemMdns.PerguntaPor(MensagemMdns.Resposta("tiudri.local", Pc), "tiudri.local"));

        var aleatorio = new Random(42);
        for (var i = 0; i < 2000; i++)
        {
            var lixo = new byte[aleatorio.Next(0, 80)];
            aleatorio.NextBytes(lixo);
            MensagemMdns.PerguntaPor(lixo, "tiudri.local");   // não pode lançar exceção
        }
        var cortada = MensagemMdns.Consulta("tiudri.local");
        Assert.Null(MensagemMdns.PerguntaPor(cortada.AsSpan(0, cortada.Length - 3), "tiudri.local"));
    }

    [Fact]
    public void Entende_nome_comprimido_e_pedido_de_resposta_direta()
    {
        // 2 perguntas: "_http._tcp.local" e "tiudri" + ponteiro para ".local" da primeira; a 2ª com bit QU.
        byte[] msg =
        [
            0, 0, 0, 0, 0, 2, 0, 0, 0, 0, 0, 0,
            5, (byte)'_', (byte)'h', (byte)'t', (byte)'t', (byte)'p', 4, (byte)'_', (byte)'t', (byte)'c', (byte)'p',
            5, (byte)'l', (byte)'o', (byte)'c', (byte)'a', (byte)'l', 0, 0, 12, 0, 1,
            6, (byte)'t', (byte)'i', (byte)'u', (byte)'d', (byte)'r', (byte)'i', 0xC0, 23, 0, 1, 0x80, 1,
        ];
        var p = MensagemMdns.PerguntaPor(msg, "tiudri.local");
        Assert.NotNull(p);
        Assert.True(p.QuerUnicast);
    }

    [Theory]
    [InlineData(null, "tiudri.local")]
    [InlineData("Tiu Dri", "tiudri.local")]
    [InlineData("lanches.local", "lanches.local")]
    [InlineData("", "")]
    [InlineData("-", "-.local")]
    public void Normaliza_o_nome(string? configurado, string esperado) =>
        Assert.Equal(esperado, NomeNaRede.Normalizar(configurado));

    [Fact]
    public void Escolhe_o_ip_da_mesma_rede_de_quem_perguntou()
    {
        var enderecos = new List<(int, IPAddress, IPAddress)>
        {
            (3, IPAddress.Parse("172.20.0.1"), IPAddress.Parse("255.255.0.0")),        // adaptador virtual
            (5, Pc, IPAddress.Parse("255.255.255.0")),                                    // Wi-Fi da loja
        };
        Assert.Equal(Pc, RespondedorMdns.EscolherIp(IPAddress.Parse("192.168.0.57"), 3, enderecos));
        Assert.Equal(Pc, RespondedorMdns.EscolherIp(IPAddress.Parse("10.0.0.2"), 5, enderecos));   // fora: usa a placa que recebeu
    }

    private class RedeFalsa : IEnderecosDaRede
    {
        public IReadOnlyList<string> Ipv4Locais() => ["192.168.0.10"];
    }

    [Theory]
    [InlineData("http://tiudri.local/", "http://192.168.0.10")]
    [InlineData("http://localhost:5000/", "http://192.168.0.10:5000")]
    [InlineData("http://192.168.0.10/#/config", "http://192.168.0.10")]
    public void Qr_code_do_cliente_usa_sempre_o_ip(string telaDaEquipe, string esperado) =>
        Assert.Equal(esperado, EnderecoDoCardapio.Resolver(Configuracao.Padrao(), new RedeFalsa(), telaDaEquipe));
}
