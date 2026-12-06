using System.Globalization;
using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore;
using TiuDri.Web.Data;
using TiuDri.Web.Endpoints;
using TiuDri.Web.Impressao;
using TiuDri.Web.Infra;

CultureInfo.DefaultThreadCurrentCulture = CultureInfo.DefaultThreadCurrentUICulture = CultureInfo.GetCultureInfo("pt-BR");

var builder = WebApplication.CreateBuilder(new WebApplicationOptions
{
    Args = args,
    // Na versão publicada (e como serviço do Windows, cuja pasta atual é C:\Windows\System32),
    // usa sempre a pasta do programa: banco, telas e cupons de teste ficam ao lado do .exe.
    ContentRootPath = Directory.Exists(Path.Combine(AppContext.BaseDirectory, "wwwroot")) ? AppContext.BaseDirectory : null,
});

builder.Host.UseWindowsService(o => o.ServiceName = "TiuDriLanches");

var pastaDados = Path.Combine(builder.Environment.ContentRootPath, "dados");
Directory.CreateDirectory(pastaDados);
var conexao = builder.Configuration.GetConnectionString("Banco")
    ?? $"Data Source={Path.Combine(pastaDados, "tiudri.db")}";

builder.Services.AddDbContext<AppDbContext>(o => o.UseSqlite(conexao));
builder.Services.AddScoped<ServicoImpressao>();
builder.Services.AddSingleton<Notificador>();
builder.Services.ConfigureHttpJsonOptions(o => o.SerializerOptions.Converters.Add(new JsonStringEnumConverter()));

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    // Cria o banco na primeira execução e aplica atualizações de estrutura nas próximas.
    scope.ServiceProvider.GetRequiredService<AppDbContext>().Database.Migrate();
}

app.UseExceptionHandler(e => e.Run(async ctx =>
{
    ctx.Response.StatusCode = 500;
    await ctx.Response.WriteAsJsonAsync(new { erro = "Erro inesperado no servidor. Tente de novo." });
}));

app.UseDefaultFiles();
app.UseStaticFiles(new StaticFileOptions
{
    // Sempre busca a versão mais nova das telas depois de uma atualização.
    OnPrepareResponse = c => c.Context.Response.Headers.CacheControl = "no-cache",
});
app.UseIdentificacaoDeAparelho();

DispositivoEndpoints.Mapear(app);
CardapioEndpoints.Mapear(app);
ComandaEndpoints.Mapear(app);
ConfigEndpoints.Mapear(app);

app.Run();

public partial class Program;
