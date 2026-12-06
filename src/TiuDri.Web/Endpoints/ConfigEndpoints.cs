using Microsoft.EntityFrameworkCore;
using TiuDri.Web.Data;
using TiuDri.Web.Domain;
using TiuDri.Web.Impressao;
using TiuDri.Web.Infra;
using static TiuDri.Web.Endpoints.Comum;

namespace TiuDri.Web.Endpoints;

public static class ConfigEndpoints
{
    public record ConfigReq(string? NomeLoja, int QuantidadeMesas, decimal TaxaServicoPercentual, string? MensagemRodape);
    public record ImpressoraReq(string? Nome, TipoImpressora Tipo, string? Destino, int Colunas, bool RemoverAcentos, bool CortarPapel);
    public record DestinoReq(TipoDocumento Tipo, int? ImpressoraId, int Copias);

    public static void Mapear(WebApplication app)
    {
        app.MapGet("/api/config", async (AppDbContext db) => await db.Configuracoes.FirstAsync());

        app.MapPut("/api/config", async (ConfigReq req, AppDbContext db, Notificador n) =>
        {
            var nome = Limpar(req.NomeLoja, 60);
            if (nome is null) return Erro("Informe o nome da lanchonete.");
            if (req.QuantidadeMesas is < 0 or > 200) return Erro("Quantidade de mesas deve ser entre 0 e 200.");
            if (req.TaxaServicoPercentual is < 0 or > 100) return Erro("Taxa de serviço deve ser entre 0 e 100%.");

            var maiorMesaEmUso = await db.Comandas.Where(c => c.Status == StatusComanda.Aberta && c.Mesa != null)
                .MaxAsync(c => c.Mesa);
            if (maiorMesaEmUso > req.QuantidadeMesas)
                return Erro($"A mesa {maiorMesaEmUso} tem comanda aberta. Feche ou transfira antes de reduzir as mesas.");

            var cfg = await db.Configuracoes.FirstAsync();
            cfg.NomeLoja = nome;
            cfg.QuantidadeMesas = req.QuantidadeMesas;
            cfg.TaxaServicoPercentual = req.TaxaServicoPercentual;
            cfg.MensagemRodape = Limpar(req.MensagemRodape, 120);
            await db.SaveChangesAsync();
            n.Publicar("comandas");
            return Results.Ok(cfg);
        });

        // ---- Impressoras
        app.MapGet("/api/impressoras", async (AppDbContext db) => await db.Impressoras.OrderBy(i => i.Nome).ToListAsync());

        app.MapGet("/api/impressoras/sistema", () =>
        {
            try { return Results.Ok(new { windows = OperatingSystem.IsWindows(), impressoras = ServicoImpressao.ImpressorasDoSistema() }); }
            catch (Exception ex) { return Erro("Não foi possível listar as impressoras do Windows: " + ex.Message); }
        });

        app.MapPost("/api/impressoras", async (ImpressoraReq req, AppDbContext db) =>
        {
            var imp = new Impressora();
            var erro = Preencher(imp, req);
            if (erro is not null) return Erro(erro);
            db.Impressoras.Add(imp);
            await db.SaveChangesAsync();
            return Results.Ok(imp);
        });

        app.MapPut("/api/impressoras/{id:int}", async (int id, ImpressoraReq req, AppDbContext db) =>
        {
            var imp = await db.Impressoras.FindAsync(id);
            if (imp is null) return Results.NotFound();
            var erro = Preencher(imp, req);
            if (erro is not null) return Erro(erro);
            await db.SaveChangesAsync();
            return Results.Ok(imp);
        });

        app.MapDelete("/api/impressoras/{id:int}", async (int id, AppDbContext db) =>
        {
            var imp = await db.Impressoras.FindAsync(id);
            if (imp is not null) { db.Impressoras.Remove(imp); await db.SaveChangesAsync(); }
            return Results.NoContent();
        });

        app.MapPost("/api/impressoras/{id:int}/teste", async (int id, AppDbContext db, ServicoImpressao srv) =>
        {
            var imp = await db.Impressoras.FindAsync(id);
            if (imp is null) return Results.NotFound();
            var cfg = await db.Configuracoes.FirstAsync();
            return Results.Ok(await srv.ImprimirEm(imp, Documentos.Teste(imp, cfg.NomeLoja, DateTime.Now), "Teste"));
        });

        // ---- Para onde vai cada documento
        app.MapGet("/api/destinos", async (AppDbContext db) =>
        {
            var salvos = await db.DestinosImpressao.ToListAsync();
            return Enum.GetValues<TipoDocumento>().Select(t =>
            {
                var d = salvos.FirstOrDefault(x => x.Tipo == t);
                return new { Tipo = t, Rotulo = Rotulos.De(t), d?.ImpressoraId, Copias = d?.Copias ?? 1 };
            });
        });

        app.MapPut("/api/destinos", async (List<DestinoReq> req, AppDbContext db) =>
        {
            var ids = await db.Impressoras.Select(i => i.Id).ToListAsync();
            foreach (var r in req)
            {
                if (r.ImpressoraId is { } iid && !ids.Contains(iid)) return Erro("Impressora inválida.");
                if (r.Copias is < 1 or > 5) return Erro("Cópias deve ser entre 1 e 5.");
                var d = await db.DestinosImpressao.FindAsync(r.Tipo);
                if (d is null) db.DestinosImpressao.Add(d = new DestinoImpressao { Tipo = r.Tipo });
                d.ImpressoraId = r.ImpressoraId;
                d.Copias = r.Copias;
            }
            await db.SaveChangesAsync();
            return Results.NoContent();
        });

        app.MapGet("/api/eventos", (HttpContext ctx, Notificador n) => n.Transmitir(ctx));
    }

    private static string? Preencher(Impressora imp, ImpressoraReq req)
    {
        var nome = Limpar(req.Nome, 60);
        var destino = Limpar(req.Destino, 260);
        if (nome is null) return "Dê um nome para a impressora.";
        if (destino is null)
            return req.Tipo switch
            {
                TipoImpressora.Windows => "Escolha a impressora do Windows.",
                TipoImpressora.Rede => "Informe o IP da impressora (ex.: 192.168.0.50:9100).",
                _ => "Informe a pasta onde salvar os arquivos.",
            };
        if (req.Colunas is < 20 or > 80) return "Colunas deve ser entre 20 e 80 (TM-T20X com papel de 80 mm = 48).";
        imp.Nome = nome;
        imp.Tipo = req.Tipo;
        imp.Destino = destino;
        imp.Colunas = req.Colunas;
        imp.RemoverAcentos = req.RemoverAcentos;
        imp.CortarPapel = req.CortarPapel;
        return null;
    }
}
