using Microsoft.AspNetCore.Mvc.Testing;

namespace TiuDri.WebApi.Tests;

/// <summary>Sobe a API de verdade com um banco SQLite temporário, apagado no fim.</summary>
public class TiuDriApiFactory : WebApplicationFactory<Program>
{
    public string Pasta { get; } = Path.Combine(Path.GetTempPath(), "tiudri-testes-" + Guid.NewGuid().ToString("N")[..8]);

    public TiuDriApiFactory()
    {
        Directory.CreateDirectory(Pasta);
        Environment.SetEnvironmentVariable("ConnectionStrings__Banco", $"Data Source={Path.Combine(Pasta, "teste.db")};Pooling=False");
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        try { Directory.Delete(Pasta, recursive: true); } catch (IOException) { }
    }
}
