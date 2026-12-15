using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using TiuDri.Domain.Repositories;
using TiuDri.Domain.Services.Impressao;
using TiuDri.Domain.Services.Mesas;
using TiuDri.Domain.Services.Relogio;
using TiuDri.Domain.Services.Rede;
using TiuDri.Infrastructure.DataAccess;
using TiuDri.Infrastructure.DataAccess.Repositories;
using TiuDri.Infrastructure.Impressao;
using TiuDri.Infrastructure.Rede;
using TiuDri.Infrastructure.Services;

namespace TiuDri.Infrastructure;

public static class DependencyInjectionExtension
{
    /// <param name="connectionString">Conexão SQLite (ex.: "Data Source=dados/tiudri.db").</param>
    /// <param name="pastaBase">Pasta do programa, para caminhos relativos (cupons de teste).</param>
    public static void AddInfrastructure(this IServiceCollection services, string connectionString, string pastaBase)
    {
        AddDbContext(services, connectionString);
        AddRepositories(services);
        AddImpressao(services, pastaBase);
        services.AddSingleton<IRelogio, Relogio>();
        services.AddSingleton<IGeradorQrCode, GeradorQrCode>();
        services.AddSingleton<IEnderecosDaRede, EnderecosDaRede>();
        services.AddSingleton<NomeNaRede>();
        services.AddSingleton<INomeNaRede>(sp => sp.GetRequiredService<NomeNaRede>());
        services.AddHostedService<RespondedorMdns>();
    }

    private static void AddDbContext(IServiceCollection services, string connectionString) =>
        services.AddDbContext<TiuDriDbContext>(o => o.UseSqlite(connectionString));

    private static void AddRepositories(IServiceCollection services)
    {
        services.AddScoped<IUnitOfWork, UnitOfWork>();
        services.AddScoped<IDispositivoRepository, DispositivoRepository>();
        services.AddScoped<IPessoaRepository, PessoaRepository>();
        services.AddScoped<ICategoriaRepository, CategoriaRepository>();
        services.AddScoped<IProdutoRepository, ProdutoRepository>();
        services.AddScoped<IIngredienteRepository, IngredienteRepository>();
        services.AddScoped<IAdicionalRepository, AdicionalRepository>();
        services.AddScoped<IComandaRepository, ComandaRepository>();
        services.AddScoped<IChamadoRepository, ChamadoRepository>();
        services.AddScoped<IConfiguracaoRepository, ConfiguracaoRepository>();
        services.AddScoped<IImpressoraRepository, ImpressoraRepository>();
        services.AddScoped<IDestinoImpressaoRepository, DestinoImpressaoRepository>();
    }

    private static void AddImpressao(IServiceCollection services, string pastaBase)
    {
        services.AddSingleton(new OpcoesImpressao(pastaBase));
        // Um driver por tipo de impressora; o serviço de impressão escolhe pelo tipo.
        services.AddSingleton<IDriverImpressora, DriverWindowsUsb>();
        services.AddSingleton<IDriverImpressora, DriverRede>();
        services.AddSingleton<IDriverImpressora, DriverArquivo>();
        services.AddSingleton<IDriverImpressora, DriverSerial>();
        services.AddSingleton<IImpressorasDoSistema, ImpressorasDoWindows>();
    }

    /// <summary>Cria o banco na primeira execução e aplica atualizações de estrutura nas próximas.</summary>
    public static async Task AplicarMigracoes(this IServiceProvider provider)
    {
        await using var scope = provider.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<TiuDriDbContext>().Database.MigrateAsync();
    }
}
