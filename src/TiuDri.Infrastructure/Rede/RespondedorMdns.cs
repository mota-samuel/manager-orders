using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Text.RegularExpressions;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using TiuDri.Domain.Services.Rede;

namespace TiuDri.Infrastructure.Rede;

/// <summary>Configuração "Rede:Nome" (padrão "tiudri") e "Rede:PortaPrincipal" (definida ao iniciar).</summary>
public partial class NomeNaRede(IConfiguration config) : INomeNaRede
{
    public string Nome { get; } = Normalizar(config["Rede:Nome"]);
    public int Porta => int.TryParse(config["Rede:PortaPrincipal"], out var p) ? p : 5000;
    public bool Respondendo { get; internal set; }
    public string? Problema { get; internal set; }

    /// <summary>"Tiu Dri" → "tiudri.local". Vazio/"-" desliga o nome (fica só o IP).</summary>
    public static string Normalizar(string? nome)
    {
        nome = (nome ?? "tiudri").Trim().ToLowerInvariant();
        if (nome.EndsWith(".local")) nome = nome[..^".local".Length];
        nome = Invalidos().Replace(nome, "");
        return nome.Length == 0 ? "" : nome + ".local";
    }

    [GeneratedRegex("[^a-z0-9-]")]
    private static partial Regex Invalidos();
}

/// <summary>
/// Responde na rede da loja por "tiudri.local" (mDNS, porta UDP 5353): a equipe digita http://tiudri.local
/// em vez do IP. Se o IP do computador mudar, o nome acompanha sozinho.
/// Convive com o mDNS do próprio Windows (porta compartilhada).
/// </summary>
public class RespondedorMdns(NomeNaRede nome, ILogger<RespondedorMdns> log) : BackgroundService
{
    private Socket? _socket;
    private readonly HashSet<string> _grupos = [];

    protected override async Task ExecuteAsync(CancellationToken parar)
    {
        if (nome.Nome.Length == 0) { nome.Problema = "Nome na rede desligado na configuração."; return; }
        try
        {
            _socket = Abrir();
        }
        catch (SocketException e)
        {
            // Alguns Windows não dividem a porta do mDNS. Se o computador se chama "tiudri", o próprio Windows responde.
            if (NomeDoComputadorAtende(nome.Nome))
            {
                nome.Respondendo = true;
                log.LogInformation("Porta mDNS ocupada ({Erro}); o Windows responde por {Nome} (nome do computador).", e.SocketErrorCode, nome.Nome);
                return;
            }
            nome.Problema = $"O Windows não deixou o sistema responder por {nome.Nome} (porta UDP {MensagemMdns.Porta}: {e.SocketErrorCode}). " +
                $"Solução: renomeie este computador para \"{nome.Nome[..^".local".Length]}\" (Configurações → Sistema → Sobre → Renomear este PC) " +
                "e reinicie; aí o próprio Windows responde pelo nome. Enquanto isso, use o IP.";
            log.LogWarning("Nome na rede desligado: {Problema}", nome.Problema);
            return;
        }

        EntrarNosGrupos();
        nome.Respondendo = true;
        log.LogInformation("Respondendo na rede como http://{Nome}", nome.Nome);
        NetworkChange.NetworkAddressChanged += AoMudarRede;
        _ = Anunciar(parar);

        var buffer = new byte[9000];
        try
        {
            while (!parar.IsCancellationRequested)
            {
                SocketReceiveMessageFromResult r;
                try
                {
                    r = await _socket.ReceiveMessageFromAsync(buffer, SocketFlags.None, new IPEndPoint(IPAddress.Any, 0), parar);
                }
                catch (SocketException) { continue; }   // ex.: ICMP "porta inalcançável" de um envio anterior
                var pergunta = MensagemMdns.PerguntaPor(buffer.AsSpan(0, r.ReceivedBytes), nome.Nome);
                if (pergunta is null || r.RemoteEndPoint is not IPEndPoint quem) continue;
                Responder(pergunta, quem, r.PacketInformation.Interface);
            }
        }
        catch (OperationCanceledException) { }
        finally
        {
            NetworkChange.NetworkAddressChanged -= AoMudarRede;
            nome.Respondendo = false;
            _socket.Dispose();
        }
    }

    /// <summary>O computador se chama igual ao nome (ex.: "TIUDRI" para tiudri.local): o Windows já responde por ele.</summary>
    public static bool NomeDoComputadorAtende(string nomeLocal) =>
        string.Equals(Environment.MachineName + ".local", nomeLocal, StringComparison.OrdinalIgnoreCase);

    private static Socket Abrir()
    {
        var s = new Socket(AddressFamily.InterNetwork, SocketType.Dgram, ProtocolType.Udp);
        try { s.ExclusiveAddressUse = false; } catch (PlatformNotSupportedException) { } catch (SocketException) { }
        s.SetSocketOption(SocketOptionLevel.Socket, SocketOptionName.ReuseAddress, true);
        s.SetSocketOption(SocketOptionLevel.IP, SocketOptionName.PacketInformation, true);
        s.Bind(new IPEndPoint(IPAddress.Any, MensagemMdns.Porta));
        s.SetSocketOption(SocketOptionLevel.IP, SocketOptionName.MulticastTimeToLive, 255);
        return s;
    }

    /// <summary>IPv4 de cada placa de rede ativa (Wi-Fi, cabo), com a máscara para achar a sub-rede de quem perguntou.</summary>
    private static List<(int Indice, IPAddress Ip, IPAddress Mascara)> Enderecos()
    {
        var lista = new List<(int, IPAddress, IPAddress)>();
        try
        {
            foreach (var n in NetworkInterface.GetAllNetworkInterfaces())
            {
                if (n.OperationalStatus != OperationalStatus.Up || n.NetworkInterfaceType == NetworkInterfaceType.Loopback) continue;
                var props = n.GetIPProperties();
                int indice;
                try { indice = props.GetIPv4Properties()?.Index ?? -1; } catch (NetworkInformationException) { continue; }
                foreach (var a in props.UnicastAddresses)
                {
                    if (a.Address.AddressFamily != AddressFamily.InterNetwork) continue;
                    var ip = a.Address.ToString();
                    if (ip.StartsWith("169.254.") || ip.StartsWith("127.")) continue;
                    lista.Add((indice, a.Address, a.IPv4Mask ?? IPAddress.Any));
                }
            }
        }
        catch (NetworkInformationException) { }
        return lista;
    }

    private void EntrarNosGrupos()
    {
        if (_socket is null) return;
        foreach (var (_, ip, _) in Enderecos())
        {
            if (!_grupos.Add(ip.ToString())) continue;
            try
            {
                _socket.SetSocketOption(SocketOptionLevel.IP, SocketOptionName.AddMembership, new MulticastOption(MensagemMdns.Grupo, ip));
            }
            catch (SocketException e)
            {
                log.LogDebug("mDNS: não entrou no grupo pela placa {Ip}: {Erro}", ip, e.SocketErrorCode);
            }
        }
    }

    /// <summary>IP que quem perguntou consegue alcançar: o da mesma sub-rede, senão o da placa que recebeu.</summary>
    public static IPAddress? EscolherIp(IPAddress quem, int indicePlaca, IReadOnlyList<(int Indice, IPAddress Ip, IPAddress Mascara)> enderecos)
    {
        var q = quem.MapToIPv4().GetAddressBytes();
        foreach (var (_, ip, mascara) in enderecos)
        {
            var a = ip.GetAddressBytes();
            var m = mascara.GetAddressBytes();
            if (m.All(b => b == 0)) continue;
            if (Enumerable.Range(0, 4).All(i => (a[i] & m[i]) == (q[i] & m[i]))) return ip;
        }
        return enderecos.FirstOrDefault(e => e.Indice == indicePlaca).Ip ?? enderecos.FirstOrDefault().Ip;
    }

    private void Responder(MensagemMdns.Pergunta pergunta, IPEndPoint quem, int indicePlaca)
    {
        var enderecos = Enderecos();
        var ip = EscolherIp(quem.Address, indicePlaca, enderecos);
        if (ip is null || _socket is null) return;
        try
        {
            if (quem.Port != MensagemMdns.Porta)
            {
                // Pergunta "comum" de DNS mandada para a porta 5353: responde só para quem perguntou.
                _socket.SendTo(MensagemMdns.Resposta(nome.Nome, ip, pergunta.Id, legado: true, pergunta.Original), quem);
                return;
            }
            var resposta = MensagemMdns.Resposta(nome.Nome, ip);
            if (pergunta.QuerUnicast) _socket.SendTo(resposta, quem);
            EnviarNoGrupo(resposta, ip);
        }
        catch (SocketException e)
        {
            log.LogDebug("mDNS: falha ao responder {Quem}: {Erro}", quem, e.SocketErrorCode);
        }
    }

    private void EnviarNoGrupo(byte[] mensagem, IPAddress pelaPlaca)
    {
        if (_socket is null) return;
        _socket.SetSocketOption(SocketOptionLevel.IP, SocketOptionName.MulticastInterface, pelaPlaca.GetAddressBytes());
        _socket.SendTo(mensagem, new IPEndPoint(MensagemMdns.Grupo, MensagemMdns.Porta));
    }

    /// <summary>Avisa a rede do IP atual (ao iniciar e quando o IP muda), como manda a RFC: 2 vezes, 1 s de intervalo.</summary>
    private async Task Anunciar(CancellationToken parar)
    {
        for (var i = 0; i < 2 && !parar.IsCancellationRequested; i++)
        {
            foreach (var (_, ip, _) in Enderecos())
            {
                try { EnviarNoGrupo(MensagemMdns.Resposta(nome.Nome, ip), ip); }
                catch (SocketException) { }
            }
            try { await Task.Delay(1000, parar); } catch (OperationCanceledException) { return; }
        }
    }

    private void AoMudarRede(object? s, EventArgs e)
    {
        try
        {
            EntrarNosGrupos();
            _ = Anunciar(CancellationToken.None);
        }
        catch (ObjectDisposedException) { }
    }
}
