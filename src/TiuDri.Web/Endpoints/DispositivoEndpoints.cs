using Microsoft.EntityFrameworkCore;
using TiuDri.Web.Data;
using TiuDri.Web.Domain;
using TiuDri.Web.Infra;
using static TiuDri.Web.Endpoints.Comum;

namespace TiuDri.Web.Endpoints;

public static class DispositivoEndpoints
{
    public record RegistrarReq(string? Nome);
    public record AtualizarReq(string? Nome, bool Ativo);

    public static void Mapear(WebApplication app)
    {
        app.MapGet("/api/eu", (HttpContext ctx) => new { ctx.Atual().Id, ctx.Atual().Nome });

        app.MapPost("/api/registrar", async (RegistrarReq req, HttpContext ctx, AppDbContext db) =>
        {
            var nome = Limpar(req.Nome, 40);
            if (nome is null) return Erro("Informe seu nome.");
            var agora = DateTime.Now;
            var d = new Dispositivo
            {
                Nome = nome,
                Token = Convert.ToHexString(System.Security.Cryptography.RandomNumberGenerator.GetBytes(24)),
                IpPrimeiroAcesso = ctx.Connection.RemoteIpAddress?.MapToIPv4().ToString(),
                UserAgent = Limpar(ctx.Request.Headers.UserAgent.ToString(), 300),
                CriadoEm = agora,
                UltimoAcesso = agora,
            };
            db.Dispositivos.Add(d);
            await db.SaveChangesAsync();
            Dispositivos.GravarCookie(ctx, d.Token);
            return Results.Ok(new { d.Id, d.Nome });
        });

        app.MapGet("/api/dispositivos", async (AppDbContext db) =>
            await db.Dispositivos.OrderBy(d => d.Nome)
                .Select(d => new { d.Id, d.Nome, d.IpPrimeiroAcesso, d.UserAgent, d.CriadoEm, d.Ativo })
                .ToListAsync());

        app.MapPut("/api/dispositivos/{id:int}", async (int id, AtualizarReq req, AppDbContext db, HttpContext ctx) =>
        {
            var d = await db.Dispositivos.FindAsync(id);
            if (d is null) return Results.NotFound();
            var nome = Limpar(req.Nome, 40);
            if (nome is null) return Erro("Informe o nome.");
            if (!req.Ativo && d.Id == ctx.Atual().Id) return Erro("Você não pode bloquear o seu próprio aparelho.");
            d.Nome = nome;
            d.Ativo = req.Ativo;
            await db.SaveChangesAsync();
            return Results.NoContent();
        });

        app.MapDelete("/api/dispositivos/{id:int}", async (int id, AppDbContext db, HttpContext ctx) =>
        {
            if (id == ctx.Atual().Id) return Erro("Você não pode remover o seu próprio aparelho.");
            await db.Dispositivos.Where(d => d.Id == id).ExecuteDeleteAsync();
            return Results.NoContent();
        });
    }
}
