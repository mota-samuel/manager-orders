using System.Security.Cryptography;
using TiuDri.Domain.Comum;
using TiuDri.Domain.Enums;
using TiuDri.Exception;
using TiuDri.Exception.ExceptionBase;

namespace TiuDri.Domain.Entities;

/// <summary>
/// Pessoa da equipe, cadastrada pelo caixa ou gerente. Num aparelho novo ela escolhe o nome:
/// a equipe espera a aprovação do caixa; caixa e gerente podem entrar com o PIN de 4 números.
/// </summary>
public class Pessoa : Entidade
{
    public const int TamanhoMaximoNome = Dispositivo.TamanhoMaximoNome;
    public const int TentativasAntesDeBloquear = 5;
    public static readonly TimeSpan TempoDeBloqueio = TimeSpan.FromMinutes(5);
    private const int Iteracoes = 20_000;

    public string Nome { get; private set; } = "";
    /// <summary>Só números, com DDD. Para contato; o acesso não depende dele.</summary>
    public string? Telefone { get; private set; }
    public NivelAcesso Nivel { get; private set; }
    public string? PinHash { get; private set; }
    public string? PinSalt { get; private set; }
    public bool Ativa { get; private set; } = true;
    public DateTime CriadaEm { get; private set; }
    public int TentativasErradas { get; private set; }
    public DateTime? BloqueadaAte { get; private set; }

    /// <summary>Caixa e gerente entram com o PIN, sem depender de aprovação.</summary>
    public bool TemPin => PinHash is not null && Nivel != NivelAcesso.Equipe;

    private Pessoa() { }

    public static Pessoa Cadastrar(string? nome, string? telefone, NivelAcesso nivel, string? pin, DateTime agora)
    {
        var p = new Pessoa { CriadaEm = agora };
        p.Atualizar(nome, telefone, nivel, true, pin);
        return p;
    }

    /// <param name="pin">null ou vazio = manter o atual.</param>
    public void Atualizar(string? nome, string? telefone, NivelAcesso nivel, bool ativa, string? pin = null)
    {
        if (!Enum.IsDefined(nivel)) throw new RegraDeNegocioException(MensagensDeErro.NIVEL_INVALIDO);
        Nome = Guarda.Texto(nome, TamanhoMaximoNome, MensagensDeErro.NOME_OBRIGATORIO);
        Telefone = NormalizarTelefone(telefone);
        Nivel = nivel;
        Ativa = ativa;
        if (nivel == NivelAcesso.Equipe)
        {
            // A equipe sempre entra com aprovação do caixa.
            PinHash = PinSalt = null;
        }
        else
        {
            if (!string.IsNullOrWhiteSpace(pin)) DefinirPin(pin);
            if (PinHash is null) throw new RegraDeNegocioException(MensagensDeErro.PIN_OBRIGATORIO);
        }
        if (!ativa) TentativasErradas = 0;
    }

    private void DefinirPin(string pin)
    {
        pin = pin.Trim();
        if (pin.Length != 4 || !pin.All(char.IsAsciiDigit)) throw new RegraDeNegocioException(MensagensDeErro.PIN_INVALIDO);
        var salt = RandomNumberGenerator.GetBytes(16);
        PinSalt = Convert.ToBase64String(salt);
        PinHash = Hash(pin, salt);
        TentativasErradas = 0;
        BloqueadaAte = null;
    }

    private static string Hash(string pin, byte[] salt) =>
        Convert.ToBase64String(Rfc2898DeriveBytes.Pbkdf2(pin, salt, Iteracoes, HashAlgorithmName.SHA256, 32));

    public bool Bloqueada(DateTime agora) => BloqueadaAte is { } ate && ate > agora;

    /// <summary>
    /// Confere o PIN. Depois de <see cref="TentativasAntesDeBloquear"/> erros seguidos o nome fica
    /// bloqueado por alguns minutos (4 números se adivinham rápido sem esse freio).
    /// </summary>
    public ResultadoPin ConferirPin(string? pin, DateTime agora)
    {
        if (!Ativa || !TemPin) return ResultadoPin.SemPin;
        if (Bloqueada(agora)) return ResultadoPin.Bloqueada;
        var certo = !string.IsNullOrEmpty(pin) && CryptographicOperations.FixedTimeEquals(
            Convert.FromBase64String(Hash(pin.Trim(), Convert.FromBase64String(PinSalt!))), Convert.FromBase64String(PinHash!));
        if (certo)
        {
            TentativasErradas = 0;
            BloqueadaAte = null;
            return ResultadoPin.Certo;
        }
        TentativasErradas++;
        if (TentativasErradas < TentativasAntesDeBloquear) return ResultadoPin.Errado;
        TentativasErradas = 0;
        BloqueadaAte = agora + TempoDeBloqueio;
        return ResultadoPin.Bloqueada;
    }

    public int TentativasRestantes => TentativasAntesDeBloquear - TentativasErradas;

    private static string? NormalizarTelefone(string? telefone)
    {
        var numeros = new string((telefone ?? "").Where(char.IsAsciiDigit).ToArray());
        if (numeros.Length == 0) return null;
        if (numeros.Length is 12 or 13 && numeros.StartsWith("55")) numeros = numeros[2..];
        if (numeros.Length is not (10 or 11)) throw new RegraDeNegocioException(MensagensDeErro.TELEFONE_INVALIDO);
        return numeros;
    }
}

public enum ResultadoPin { Certo, Errado, Bloqueada, SemPin }
