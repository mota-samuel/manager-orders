using TiuDri.Application.Impressao;
using TiuDri.Domain.Comum;
using TiuDri.Domain.Entities;
using TiuDri.Domain.Enums;
using TiuDri.Domain.ValueObjects;
using TiuDri.Exception.ExceptionBase;
using TiuDri.Infrastructure.Impressao;
using TiuDri.UnitTests.Utilitarios;

namespace TiuDri.UnitTests.Domain;

/// <summary>Pix "copia e cola" (BR Code) com o valor da conta.</summary>
public class PixTests
{
    private static readonly DateTime Agora = new(2026, 12, 14, 20, 0, 0);

    /// <summary>O campo de valor ("54" + tamanho + valor) vem logo depois da moeda ("5303986").</summary>
    private static string Valor(string copiaECola)
    {
        var i = copiaECola.IndexOf("5303986") + 7;
        return copiaECola.Substring(i, 4 + int.Parse(copiaECola.Substring(i + 2, 2)));
    }

    private static Configuracao ComPix()
    {
        var cfg = Configuracao.Padrao();
        cfg.AtualizarPix(TipoChavePix.Celular, "(19) 99999-0000", "Tiu Dri Lanches", "Campinas");
        return cfg;
    }

    [Fact]
    public void Crc_bate_com_o_exemplo_do_manual_do_banco_central()
    {
        const string exemplo = "00020126580014br.gov.bcb.pix0136123e4567-e12b-12d1-a456-4266554400005204000053039865802BR"
            + "5913Fulano de Tal6008BRASILIA62070503***6304";
        Assert.Equal("1D3D", Pix.Crc16(exemplo).ToString("X4"));
    }

    [Fact]
    public void Monta_o_copia_e_cola_com_valor_e_crc_valido()
    {
        var texto = ComPix().PixCopiaECola(37.5m, "COMANDA 12")!;

        Assert.StartsWith("000201", texto);
        Assert.Contains("0014br.gov.bcb.pix0114+5519999990000", texto);
        Assert.Contains("540537.50", texto);           // valor com ponto e 2 casas
        Assert.Contains("5915TIU DRI LANCHES", texto);   // nome sem acento, maiúsculo
        Assert.Contains("6008CAMPINAS", texto);
        Assert.Contains("62130509COMANDA12", texto);    // identificador só com letras e números
        Assert.Equal(Pix.Crc16(texto[..^4]).ToString("X4"), texto[^4..]);
    }

    [Theory]
    [InlineData(TipoChavePix.Celular, "(19) 99999-0000", "+5519999990000")]
    [InlineData(TipoChavePix.Celular, "+55 19 99999-0000", "+5519999990000")]
    [InlineData(TipoChavePix.Celular, "1933330000", "+551933330000")]
    [InlineData(TipoChavePix.Cpf, "123.456.789-09", "12345678909")]
    [InlineData(TipoChavePix.Cnpj, "12.345.678/0001-90", "12345678000190")]
    [InlineData(TipoChavePix.Email, " Pix@Lanche.com ", "pix@lanche.com")]
    [InlineData(TipoChavePix.Aleatoria, "123E4567-E89B-12D3-A456-426614174000", "123e4567-e89b-12d3-a456-426614174000")]
    public void Normaliza_a_chave(TipoChavePix tipo, string informada, string esperada) =>
        Assert.Equal(esperada, Pix.NormalizarChave(tipo, informada));

    [Theory]
    [InlineData(TipoChavePix.Celular, "99999")]
    [InlineData(TipoChavePix.Cpf, "123.456")]
    [InlineData(TipoChavePix.Email, "sem-arroba")]
    [InlineData(TipoChavePix.Aleatoria, "abc")]
    public void Recusa_chave_que_nao_combina_com_o_tipo(TipoChavePix tipo, string chave) =>
        Assert.Throws<RegraDeNegocioException>(() => Pix.NormalizarChave(tipo, chave));

    [Fact]
    public void Nome_e_cidade_sao_obrigatorios_e_chave_vazia_desliga()
    {
        var cfg = Configuracao.Padrao();
        Assert.Throws<RegraDeNegocioException>(() => cfg.AtualizarPix(TipoChavePix.Celular, "19999990000", "", "Campinas"));
        cfg.AtualizarPix(TipoChavePix.Celular, "19999990000", "Lanchonete do João da Silva Souza", "São José dos Campos");
        Assert.Equal("LANCHONETE DO JOAO DA SIL", cfg.PixNome);   // sem acento e cortado em 25
        Assert.Equal("SAO JOSE DOS CA", cfg.PixCidade);
        Assert.Equal("(19) 99999-0000", cfg.PixChaveParaExibir);

        cfg.AtualizarPix(TipoChavePix.Celular, "", null, null);
        Assert.False(cfg.PixAtivo);
        Assert.Null(cfg.PixCopiaECola(10m));
    }

    [Fact]
    public void Pre_conta_nao_sai_com_pix_mesmo_configurado()
    {
        var c = Criar.ComandaMesa();
        c.AdicionarItem(Criar.XSalada(), new OpcoesDoItem(2, null, [], []), "Ana", Agora);
        c.Salvar();
        foreach (var pessoas in new int?[] { null, 3 })
        {
            var cupom = Documentos.PreConta(c, ComPix(), "Ana", Agora, 48, pessoas);
            Assert.DoesNotContain(cupom.Linhas, l => l.QrCode is not null || l.Texto.Contains("PIX"));
        }
    }

    [Fact]
    public void Cupom_do_pix_tem_a_conta_e_o_qr_juntos()
    {
        var c = Criar.ComandaMesa(5);
        c.AdicionarItem(Criar.XSalada(), new OpcoesDoItem(2, null, [], []), "Ana", Agora);   // 2 x 19,90
        c.Salvar();

        // Conta de 39,80 + 3,98 de taxa − 1,78 de desconto = 42,00, toda no Pix.
        var cupom = Documentos.CobrancaPix(c, ComPix(), 42m, c.ItensEmAberto, 3.98m, 1.78m, "Ana", Agora, 32);

        var texto = cupom.ParaTexto();
        Assert.Contains("Mesa 5", texto);
        Assert.Contains("2x X-Salada", texto);
        Assert.Contains("Taxa de serviço", texto);
        Assert.Contains("Desconto", texto);
        Assert.Contains("PAGAMENTO COM PIX", texto);
        Assert.DoesNotContain("Valor no Pix", texto);   // o Pix paga tudo
        Assert.Contains("Obrigado", texto);             // rodapé do comprovante
        Assert.Equal("540542.00", Valor(Assert.Single(cupom.Linhas, l => l.QrCode is not null).QrCode!));
        // A conta vem antes do QR.
        Assert.True(texto.IndexOf("2x X-Salada") < texto.IndexOf("[QR CODE"));

        // Parte no Pix, parte em dinheiro: o cupom mostra quanto vai no Pix.
        texto = Documentos.CobrancaPix(c, ComPix(), 20m, c.ItensEmAberto, 0, 0, "Ana", Agora, 32).ParaTexto();
        Assert.Contains("Valor no Pix", texto);
    }

    [Theory]
    [InlineData(48, 576)]
    [InlineData(32, 384)]
    public void Qr_vai_para_a_impressora_como_imagem_na_largura_do_papel(int colunas, int pontos)
    {
        var bytes = EscPos.QrCodeComoImagem(ComPix().PixCopiaECola(10m)!, colunas);
        // GS v 0: largura em bytes = pontos / 8.
        Assert.Equal([0x1D, (byte)'v', (byte)'0', 0, (byte)(pontos / 8), 0], bytes.Skip(3).Take(6));
    }
}
