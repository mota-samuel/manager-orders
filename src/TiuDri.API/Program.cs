using System.Globalization;
using System.Text.Json.Serialization;
using TiuDri.API.Filters;
using TiuDri.API.Middleware;
using TiuDri.API.Notificacao;
using TiuDri.API.Rede;
using TiuDri.API.Seguranca;
using TiuDri.Application;
using TiuDri.Domain.Services.Notificacao;
using TiuDri.Domain.Services.UsuarioLogado;
using TiuDri.Infrastructure;

CultureInfo.DefaultThreadCurrentCulture = CultureInfo.DefaultThreadCurrentUICulture = CultureInfo.GetCultureInfo("pt-BR");

var builder = WebApplication.CreateBuilder(new WebApplicationOptions
{
    Args = args,
    // Na versão publicada (e como serviço do Windows, cuja pasta atual é C:\Windows\System32),
    // usa sempre a pasta do programa: banco, telas e cupons de teste ficam ao lado do .exe.
    ContentRootPath = Directory.Exists(Path.Combine(AppContext.BaseDirectory, "wwwroot")) ? AppContext.BaseDirectory : null,
});

builder.Host.UseWindowsService(o => o.ServiceName = "TiuDriLanches");

// Sem endereço fixo (--urls / ASPNETCORE_URLS): porta 80 se estiver livre, mais a 5000 de sempre.
if (string.IsNullOrWhiteSpace(builder.Configuration["Urls"]))
{
    var portas = PortasHttp.Escolher(builder.Configuration.GetValue("Rede:Porta", 80));
    builder.WebHost.UseUrls([.. portas.Select(p => $"http://0.0.0.0:{p}")]);
    builder.Configuration["Rede:PortaPrincipal"] = portas[0].ToString();
}
else if (System.Text.RegularExpressions.Regex.Match(builder.Configuration["Urls"]!, @":(\d+)") is { Success: true } porta)
{
    builder.Configuration["Rede:PortaPrincipal"] = porta.Groups[1].Value;
}
// Telas da camada Presentation (biblioteca de arquivos estáticos) durante o desenvolvimento.
builder.WebHost.UseStaticWebAssets();

var pastaBase = builder.Environment.ContentRootPath;
var pastaDados = Path.Combine(pastaBase, "dados");
Directory.CreateDirectory(pastaDados);
var conexao = builder.Configuration.GetConnectionString("Banco") ?? $"Data Source={Path.Combine(pastaDados, "tiudri.db")}";

builder.Services.AddControllers(o => o.Filters.Add<ExceptionFilter>())
    .AddJsonOptions(o => o.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));

builder.Services.AddApplication();
builder.Services.AddInfrastructure(conexao, pastaBase);

builder.Services.AddScoped<IUsuarioLogado, UsuarioLogado>();
builder.Services.AddSingleton<NotificadorSse>();
builder.Services.AddSingleton<INotificador>(sp => sp.GetRequiredService<NotificadorSse>());

var app = builder.Build();

await app.Services.AplicarMigracoes();

app.UseDefaultFiles();
app.UseStaticFiles(new StaticFileOptions
{
    // Sempre busca a versão mais nova das telas depois de uma atualização.
    OnPrepareResponse = c => c.Context.Response.Headers.CacheControl = "no-cache",
});
app.UseMiddleware<IdentificacaoAparelhoMiddleware>();
app.MapControllers();

// Link curto do QR Code da mesa (/m/4/abc123...): abre a tela do cliente, que lê mesa e código do endereço.
app.MapGet("/m/{mesa:int}/{token}", (IWebHostEnvironment env) =>
{
    var arquivo = env.WebRootFileProvider.GetFileInfo("mesa.html");
    return arquivo.Exists ? Results.Stream(arquivo.CreateReadStream(), "text/html; charset=utf-8") : Results.NotFound();
});

await app.RunAsync();

/// <summary>Exposto para os testes de integração (WebApplicationFactory).</summary>
public partial class Program;
