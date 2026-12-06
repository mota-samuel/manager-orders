using System.Collections.Concurrent;
using System.Threading.Channels;

namespace TiuDri.Web.Infra;

/// <summary>
/// Avisa todos os aparelhos conectados quando algo muda (Server-Sent Events),
/// para as telas se atualizarem sozinhas.
/// </summary>
public class Notificador
{
    private readonly ConcurrentDictionary<Guid, Channel<string>> _clientes = new();

    public void Publicar(string evento, object? dados = null)
    {
        var json = System.Text.Json.JsonSerializer.Serialize(new { evento, dados },
            new System.Text.Json.JsonSerializerOptions(System.Text.Json.JsonSerializerDefaults.Web));
        foreach (var c in _clientes.Values) c.Writer.TryWrite(json);
    }

    public async Task Transmitir(HttpContext ctx)
    {
        ctx.Response.Headers.ContentType = "text/event-stream";
        ctx.Response.Headers.CacheControl = "no-cache";
        ctx.Response.Headers["X-Accel-Buffering"] = "no";

        var id = Guid.NewGuid();
        var canal = Channel.CreateBounded<string>(new BoundedChannelOptions(100) { FullMode = BoundedChannelFullMode.DropOldest });
        _clientes[id] = canal;
        var ct = ctx.RequestAborted;
        try
        {
            await ctx.Response.WriteAsync(": conectado\n\n", ct);
            await ctx.Response.Body.FlushAsync(ct);
            while (!ct.IsCancellationRequested)
            {
                using var espera = CancellationTokenSource.CreateLinkedTokenSource(ct);
                espera.CancelAfter(TimeSpan.FromSeconds(20));
                try
                {
                    var msg = await canal.Reader.ReadAsync(espera.Token);
                    await ctx.Response.WriteAsync($"data: {msg}\n\n", ct);
                }
                catch (OperationCanceledException) when (!ct.IsCancellationRequested)
                {
                    await ctx.Response.WriteAsync(": ping\n\n", ct); // mantém a conexão viva
                }
                await ctx.Response.Body.FlushAsync(ct);
            }
        }
        catch (OperationCanceledException) { }
        finally { _clientes.TryRemove(id, out _); }
    }
}
