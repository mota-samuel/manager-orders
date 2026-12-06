using System.Net;
using System.Text;

namespace TiuDri.Infrastructure.Rede;

/// <summary>
/// O mínimo de mDNS (RFC 6762) para responder "quem é tiudri.local?" com o IP deste computador.
/// É o mesmo mecanismo que impressoras e o iPhone usam para se achar na rede, sem roteador nem internet.
/// </summary>
public static class MensagemMdns
{
    public const int Porta = 5353;
    public static readonly IPAddress Grupo = IPAddress.Parse("224.0.0.251");

    private const ushort TipoA = 1;
    private const ushort TipoQualquer = 255;
    private const ushort ClasseIn = 1;
    private const ushort BitUnicast = 0x8000;   // na pergunta: "responda direto para mim" (QU)
    private const ushort BitTrocaCache = 0x8000; // na resposta: "esqueça o IP antigo" (cache-flush)
    public const uint ValidadeSegundos = 120;

    public record Pergunta(ushort Id, bool QuerUnicast, byte[] Original, int FimDaPergunta);

    /// <summary>
    /// Se a mensagem é uma pergunta pelo endereço IPv4 de <paramref name="nome"/>, devolve os dados para responder.
    /// Mensagens malformadas ou que não são para nós retornam null (nunca lançam).
    /// </summary>
    public static Pergunta? PerguntaPor(ReadOnlySpan<byte> msg, string nome)
    {
        try
        {
            if (msg.Length < 12) return null;
            var id = Ler16(msg, 0);
            var flags = Ler16(msg, 2);
            if ((flags & 0x8000) != 0) return null;          // é resposta de outro aparelho
            if ((flags & 0x7800) != 0) return null;          // opcode diferente de consulta
            var perguntas = Ler16(msg, 4);
            var pos = 12;
            for (var i = 0; i < perguntas && i < 32; i++)
            {
                var inicio = pos;
                var lido = LerNome(msg, ref pos);
                if (pos + 4 > msg.Length) return null;
                var tipo = Ler16(msg, pos);
                var classe = Ler16(msg, pos + 2);
                pos += 4;
                if ((classe & 0x7FFF) != ClasseIn) continue;
                if (tipo != TipoA && tipo != TipoQualquer) continue;
                if (!string.Equals(lido, nome, StringComparison.OrdinalIgnoreCase)) continue;
                // Guarda só esta pergunta (sem compressão de nome) para ecoar em resposta unicast "legada".
                var original = new List<byte>();
                original.AddRange(EscreverNome(nome));
                original.AddRange([(byte)(tipo >> 8), (byte)tipo, 0, 1]);
                return new Pergunta(id, (classe & BitUnicast) != 0, [.. original], inicio);
            }
            return null;
        }
        catch (FormatException)
        {
            return null;
        }
    }

    /// <summary>
    /// Resposta "nome → IP". <paramref name="legado"/> = quem perguntou não é um aparelho mDNS de verdade
    /// (porta de origem diferente de 5353): repete o id e a pergunta e usa validade curta, como manda a RFC.
    /// </summary>
    public static byte[] Resposta(string nome, IPAddress ip, ushort id = 0, bool legado = false, byte[]? pergunta = null)
    {
        var m = new List<byte>();
        Escrever16(m, legado ? id : (ushort)0);
        Escrever16(m, 0x8400);                                     // resposta + autoridade
        Escrever16(m, (ushort)(legado && pergunta is not null ? 1 : 0));
        Escrever16(m, 1);                                          // 1 resposta
        Escrever16(m, 0);
        Escrever16(m, 0);
        if (legado && pergunta is not null) m.AddRange(pergunta);
        m.AddRange(EscreverNome(nome));
        Escrever16(m, TipoA);
        Escrever16(m, (ushort)(legado ? ClasseIn : ClasseIn | BitTrocaCache));
        var ttl = legado ? 10u : ValidadeSegundos;
        m.AddRange([(byte)(ttl >> 24), (byte)(ttl >> 16), (byte)(ttl >> 8), (byte)ttl]);
        Escrever16(m, 4);
        m.AddRange(ip.MapToIPv4().GetAddressBytes());
        return [.. m];
    }

    /// <summary>Pergunta simples (usada nos testes e para conferir se o nome já está em uso).</summary>
    public static byte[] Consulta(string nome, ushort id = 0)
    {
        var m = new List<byte>();
        Escrever16(m, id);
        Escrever16(m, 0);
        Escrever16(m, 1);
        Escrever16(m, 0); Escrever16(m, 0); Escrever16(m, 0);
        m.AddRange(EscreverNome(nome));
        Escrever16(m, TipoA);
        Escrever16(m, ClasseIn);
        return [.. m];
    }

    /// <summary>Lê o IP de uma resposta (para os testes).</summary>
    public static IPAddress? IpDaResposta(ReadOnlySpan<byte> msg)
    {
        if (msg.Length < 12) return null;
        var pos = 12;
        for (var i = 0; i < Ler16(msg, 4); i++) { LerNome(msg, ref pos); pos += 4; }
        for (var i = 0; i < Ler16(msg, 6); i++)
        {
            LerNome(msg, ref pos);
            var tipo = Ler16(msg, pos);
            var tamanho = Ler16(msg, pos + 8);
            pos += 10;
            if (tipo == TipoA && tamanho == 4) return new IPAddress(msg.Slice(pos, 4));
            pos += tamanho;
        }
        return null;
    }

    private static ushort Ler16(ReadOnlySpan<byte> m, int pos) =>
        pos + 2 <= m.Length ? (ushort)(m[pos] << 8 | m[pos + 1]) : throw new FormatException();

    private static void Escrever16(List<byte> m, ushort v) { m.Add((byte)(v >> 8)); m.Add((byte)v); }

    /// <summary>Lê um nome DNS (com ou sem compressão por ponteiro).</summary>
    private static string LerNome(ReadOnlySpan<byte> m, ref int pos)
    {
        var partes = new List<string>();
        var p = pos;
        var saltou = false;
        for (var saltos = 0; ; )
        {
            if (p >= m.Length) throw new FormatException();
            int tam = m[p];
            if (tam == 0) { p++; break; }
            if ((tam & 0xC0) == 0xC0)
            {
                if (++saltos > 16) throw new FormatException();
                var destino = (tam & 0x3F) << 8 | (p + 1 < m.Length ? m[p + 1] : throw new FormatException());
                if (!saltou) { pos = p + 2; saltou = true; }
                p = destino;
                continue;
            }
            if (tam > 63 || p + 1 + tam > m.Length) throw new FormatException();
            partes.Add(Encoding.UTF8.GetString(m.Slice(p + 1, tam)));
            p += 1 + tam;
        }
        if (!saltou) pos = p;
        return string.Join('.', partes);
    }

    private static byte[] EscreverNome(string nome)
    {
        var m = new List<byte>();
        foreach (var parte in nome.TrimEnd('.').Split('.'))
        {
            var b = Encoding.UTF8.GetBytes(parte);
            m.Add((byte)b.Length);
            m.AddRange(b);
        }
        m.Add(0);
        return [.. m];
    }
}
