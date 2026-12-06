using System.Net;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;

namespace TiuDri.WebApi.Tests;

/// <summary>Sobe a API de verdade com um banco SQLite temporário, apagado no fim.</summary>
public class TiuDriApiFactory : WebApplicationFactory<Program>
{
    /// <summary>Cabeçalho que faz a requisição vir "de um celular na rede" em vez do computador do caixa.</summary>
    public const string Remoto = "X-Teste-Remoto";

    public string Pasta { get; } = Path.Combine(Path.GetTempPath(), "tiudri-testes-" + Guid.NewGuid().ToString("N")[..8]);

    public TiuDriApiFactory()
    {
        Directory.CreateDirectory(Pasta);
        Environment.SetEnvironmentVariable("ConnectionStrings__Banco", $"Data Source={Path.Combine(Pasta, "teste.db")};Pooling=False");
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder) =>
        builder.ConfigureServices(s => s.AddTransient<IStartupFilter, IpDeTeste>());

    /// <summary>O servidor de teste não tem IP de origem: por padrão é o caixa (127.0.0.1); com <see cref="Remoto"/>, um celular.</summary>
    private class IpDeTeste : IStartupFilter
    {
        public Action<IApplicationBuilder> Configure(Action<IApplicationBuilder> next) => app =>
        {
            app.Use((ctx, proximo) =>
            {
                ctx.Connection.RemoteIpAddress = ctx.Request.Headers.ContainsKey(Remoto) ? IPAddress.Parse("192.168.0.50") : IPAddress.Loopback;
                return proximo(ctx);
            });
            next(app);
        };
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        try { Directory.Delete(Pasta, recursive: true); } catch (IOException) { }
    }
}
