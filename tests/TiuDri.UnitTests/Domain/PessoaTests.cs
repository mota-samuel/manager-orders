using TiuDri.Domain.Entities;
using TiuDri.Domain.Enums;
using TiuDri.Exception.ExceptionBase;

namespace TiuDri.UnitTests.Domain;

/// <summary>Pessoas da equipe: PIN de caixa/gerente, bloqueio por tentativas e aprovação de aparelho novo.</summary>
public class PessoaTests
{
    private static readonly DateTime Agora = new(2026, 12, 15, 19, 0, 0);

    [Fact]
    public void Pin_fica_guardado_com_hash_e_confere()
    {
        var p = Pessoa.Cadastrar("Duda", "(19) 99999-0000", NivelAcesso.Gerente, "2468", Agora);
        Assert.True(p.TemPin);
        Assert.DoesNotContain("2468", p.PinHash);
        Assert.Equal(ResultadoPin.Errado, p.ConferirPin("1111", Agora));
        Assert.Equal(ResultadoPin.Certo, p.ConferirPin("2468", Agora));
        Assert.Equal(Pessoa.TentativasAntesDeBloquear, p.TentativasRestantes);   // acertar zera os erros
    }

    [Fact]
    public void Mesmo_pin_em_duas_pessoas_gera_hash_diferente()
    {
        var a = Pessoa.Cadastrar("A", null, NivelAcesso.Caixa, "1234", Agora);
        var b = Pessoa.Cadastrar("B", null, NivelAcesso.Caixa, "1234", Agora);
        Assert.NotEqual(a.PinHash, b.PinHash);
    }

    [Fact]
    public void Cinco_erros_bloqueiam_por_alguns_minutos()
    {
        var p = Pessoa.Cadastrar("Duda", null, NivelAcesso.Gerente, "2468", Agora);
        for (var i = 0; i < Pessoa.TentativasAntesDeBloquear - 1; i++) Assert.Equal(ResultadoPin.Errado, p.ConferirPin("0000", Agora));
        Assert.Equal(ResultadoPin.Bloqueada, p.ConferirPin("0000", Agora));
        Assert.Equal(ResultadoPin.Bloqueada, p.ConferirPin("2468", Agora.AddMinutes(1)));   // nem o certo passa
        Assert.Equal(ResultadoPin.Certo, p.ConferirPin("2468", Agora + Pessoa.TempoDeBloqueio + TimeSpan.FromSeconds(1)));
    }

    [Theory]
    [InlineData("123")]
    [InlineData("12345")]
    [InlineData("12a4")]
    public void Pin_precisa_de_4_numeros(string pin) =>
        Assert.Throws<RegraDeNegocioException>(() => Pessoa.Cadastrar("Duda", null, NivelAcesso.Caixa, pin, Agora));

    [Fact]
    public void Caixa_e_gerente_precisam_de_pin_e_equipe_nao_tem()
    {
        Assert.Throws<RegraDeNegocioException>(() => Pessoa.Cadastrar("Duda", null, NivelAcesso.Gerente, null, Agora));
        var p = Pessoa.Cadastrar("Léo", null, NivelAcesso.Caixa, "1357", Agora);
        p.Atualizar("Léo", null, NivelAcesso.Equipe, true);
        Assert.False(p.TemPin);
        Assert.Null(p.PinHash);
        Assert.Equal(ResultadoPin.SemPin, p.ConferirPin("1357", Agora));
        // Volta a caixa: precisa de PIN novo.
        Assert.Throws<RegraDeNegocioException>(() => p.Atualizar("Léo", null, NivelAcesso.Caixa, true));
        p.Atualizar("Léo", null, NivelAcesso.Caixa, true, "9753");
        Assert.True(p.TemPin);
    }

    [Theory]
    [InlineData("(19) 99805-4455", "19998054455")]
    [InlineData("+55 19 3232-1010", "1932321010")]
    [InlineData("", null)]
    public void Telefone_guarda_so_os_numeros(string informado, string? esperado) =>
        Assert.Equal(esperado, Pessoa.Cadastrar("Bia", informado, NivelAcesso.Equipe, null, Agora).Telefone);

    [Fact]
    public void Telefone_incompleto_e_recusado() =>
        Assert.Throws<RegraDeNegocioException>(() => Pessoa.Cadastrar("Bia", "99999", NivelAcesso.Equipe, null, Agora));

    [Fact]
    public void Aparelho_da_equipe_espera_aprovacao_e_o_pedido_expira()
    {
        var bia = Pessoa.Cadastrar("Bia", null, NivelAcesso.Equipe, null, Agora);
        var d = Dispositivo.DaPessoa(bia, "tok", "192.168.0.50", "Android", Agora, aprovadoPor: null);
        Assert.Equal("Bia", d.Nome);
        Assert.Equal(SituacaoAparelho.Pendente, d.Situacao);
        Assert.True(d.Pendente(Agora.AddMinutes(9)));
        Assert.True(d.Expirado(Agora + Dispositivo.ValidadeDoPedido + TimeSpan.FromSeconds(1)));
        Assert.Throws<RegraDeNegocioException>(() => d.Aprovar("Caixa", Agora.AddMinutes(11)));

        var outro = Dispositivo.DaPessoa(bia, "tok2", null, null, Agora, aprovadoPor: null);
        outro.Aprovar("Computador do caixa", Agora.AddMinutes(2));
        Assert.Equal(SituacaoAparelho.Aprovado, outro.Situacao);
        Assert.Throws<RegraDeNegocioException>(() => outro.Recusar());   // já respondido
    }

    [Fact]
    public void Aparelho_segue_nome_e_nivel_da_pessoa()
    {
        var p = Pessoa.Cadastrar("Léo", null, NivelAcesso.Equipe, null, Agora);
        var d = Dispositivo.DaPessoa(p, "tok", null, null, Agora, aprovadoPor: "PIN");
        p.Atualizar("Leonardo", null, NivelAcesso.Caixa, true, "1212");
        d.Vincular(p);
        Assert.Equal("Leonardo", d.Nome);
        Assert.Equal(NivelAcesso.Caixa, d.Nivel);
        Assert.Equal(SituacaoAparelho.Aprovado, d.Situacao);
    }
}
