using Microsoft.EntityFrameworkCore;
using TiuDri.Web.Data;
using TiuDri.Web.Domain;
using TiuDri.Web.Infra;
using static TiuDri.Web.Endpoints.Comum;

namespace TiuDri.Web.Endpoints;

public static class CardapioEndpoints
{
    public record CategoriaReq(string? Nome, int Ordem, bool Ativo = true);
    public record IngredienteReq(string? Nome);
    public record AdicionalReq(string? Nome, decimal Preco, bool Ativo = true);
    public record ProdutoReq(string? Nome, string? Descricao, decimal Preco, int CategoriaId, bool Ativo,
        List<int>? IngredienteIds, List<int>? AdicionalIds);

    public static void Mapear(WebApplication app)
    {
        // Cardápio usado na tela de pedido: só o que está ativo.
        app.MapGet("/api/cardapio", async (AppDbContext db) =>
        {
            var cats = await db.Categorias.Where(c => c.Ativo)
                .Include(c => c.Produtos.Where(p => p.Ativo)).ThenInclude(p => p.Ingredientes)
                .Include(c => c.Produtos.Where(p => p.Ativo)).ThenInclude(p => p.Adicionais)
                .AsSplitQuery().ToListAsync();
            return cats.OrderBy(c => c.Ordem).ThenBy(c => c.Nome).Select(c => new
            {
                c.Id, c.Nome,
                Produtos = c.Produtos.OrderBy(p => p.Nome).Select(p => new
                {
                    p.Id, p.Nome, p.Descricao, p.Preco,
                    Ingredientes = p.Ingredientes.OrderBy(i => i.Nome).Select(i => new { i.Id, i.Nome }),
                    Adicionais = p.Adicionais.Where(a => a.Ativo).OrderBy(a => a.Nome).Select(a => new { a.Id, a.Nome, a.Preco }),
                }),
            });
        });

        // ---- Categorias
        app.MapGet("/api/categorias", async (AppDbContext db) =>
            (await db.Categorias.Select(c => new { c.Id, c.Nome, c.Ordem, c.Ativo, QtdProdutos = c.Produtos.Count }).ToListAsync())
                .OrderBy(c => c.Ordem).ThenBy(c => c.Nome));

        app.MapPost("/api/categorias", async (CategoriaReq req, AppDbContext db, Notificador n) =>
        {
            var nome = Limpar(req.Nome, 60);
            if (nome is null) return Erro("Informe o nome da categoria.");
            var c = new Categoria { Nome = nome, Ordem = req.Ordem, Ativo = req.Ativo };
            db.Categorias.Add(c);
            await db.SaveChangesAsync();
            n.Publicar("cardapio");
            return Results.Ok(new { c.Id });
        });

        app.MapPut("/api/categorias/{id:int}", async (int id, CategoriaReq req, AppDbContext db, Notificador n) =>
        {
            var c = await db.Categorias.FindAsync(id);
            if (c is null) return Results.NotFound();
            var nome = Limpar(req.Nome, 60);
            if (nome is null) return Erro("Informe o nome da categoria.");
            (c.Nome, c.Ordem, c.Ativo) = (nome, req.Ordem, req.Ativo);
            await db.SaveChangesAsync();
            n.Publicar("cardapio");
            return Results.NoContent();
        });

        app.MapDelete("/api/categorias/{id:int}", async (int id, AppDbContext db, Notificador n) =>
        {
            if (await db.Produtos.AnyAsync(p => p.CategoriaId == id))
                return Erro("Esta categoria tem produtos. Mova ou exclua os produtos antes.");
            await db.Categorias.Where(c => c.Id == id).ExecuteDeleteAsync();
            n.Publicar("cardapio");
            return Results.NoContent();
        });

        // ---- Ingredientes
        app.MapGet("/api/ingredientes", async (AppDbContext db) =>
            (await db.Ingredientes.Select(i => new { i.Id, i.Nome, QtdProdutos = i.Produtos.Count }).ToListAsync())
                .OrderBy(i => i.Nome));

        app.MapPost("/api/ingredientes", async (IngredienteReq req, AppDbContext db, Notificador n) =>
        {
            var nome = Limpar(req.Nome, 60);
            if (nome is null) return Erro("Informe o nome do ingrediente.");
            var i = new Ingrediente { Nome = nome };
            db.Ingredientes.Add(i);
            await db.SaveChangesAsync();
            n.Publicar("cardapio");
            return Results.Ok(new { i.Id });
        });

        app.MapPut("/api/ingredientes/{id:int}", async (int id, IngredienteReq req, AppDbContext db, Notificador n) =>
        {
            var i = await db.Ingredientes.FindAsync(id);
            if (i is null) return Results.NotFound();
            var nome = Limpar(req.Nome, 60);
            if (nome is null) return Erro("Informe o nome do ingrediente.");
            i.Nome = nome;
            await db.SaveChangesAsync();
            n.Publicar("cardapio");
            return Results.NoContent();
        });

        app.MapDelete("/api/ingredientes/{id:int}", async (int id, AppDbContext db, Notificador n) =>
        {
            var i = await db.Ingredientes.FindAsync(id);
            if (i is not null) { db.Ingredientes.Remove(i); await db.SaveChangesAsync(); }
            n.Publicar("cardapio");
            return Results.NoContent();
        });

        // ---- Adicionais
        app.MapGet("/api/adicionais", async (AppDbContext db) =>
            (await db.Adicionais.Select(a => new { a.Id, a.Nome, a.Preco, a.Ativo, QtdProdutos = a.Produtos.Count }).ToListAsync())
                .OrderBy(a => a.Nome));

        app.MapPost("/api/adicionais", async (AdicionalReq req, AppDbContext db, Notificador n) =>
        {
            var nome = Limpar(req.Nome, 60);
            if (nome is null) return Erro("Informe o nome do adicional.");
            if (req.Preco < 0) return Erro("O preço não pode ser negativo.");
            var a = new Adicional { Nome = nome, Preco = req.Preco, Ativo = req.Ativo };
            db.Adicionais.Add(a);
            await db.SaveChangesAsync();
            n.Publicar("cardapio");
            return Results.Ok(new { a.Id });
        });

        app.MapPut("/api/adicionais/{id:int}", async (int id, AdicionalReq req, AppDbContext db, Notificador n) =>
        {
            var a = await db.Adicionais.FindAsync(id);
            if (a is null) return Results.NotFound();
            var nome = Limpar(req.Nome, 60);
            if (nome is null) return Erro("Informe o nome do adicional.");
            if (req.Preco < 0) return Erro("O preço não pode ser negativo.");
            (a.Nome, a.Preco, a.Ativo) = (nome, req.Preco, req.Ativo);
            await db.SaveChangesAsync();
            n.Publicar("cardapio");
            return Results.NoContent();
        });

        app.MapDelete("/api/adicionais/{id:int}", async (int id, AppDbContext db, Notificador n) =>
        {
            var a = await db.Adicionais.FindAsync(id);
            if (a is not null) { db.Adicionais.Remove(a); await db.SaveChangesAsync(); }
            n.Publicar("cardapio");
            return Results.NoContent();
        });

        // ---- Produtos
        app.MapGet("/api/produtos", async (AppDbContext db) =>
        {
            var lista = await db.Produtos.Include(p => p.Categoria).Include(p => p.Ingredientes).Include(p => p.Adicionais)
                .AsSplitQuery().ToListAsync();
            return lista.OrderBy(p => p.Categoria!.Ordem).ThenBy(p => p.Categoria!.Nome).ThenBy(p => p.Nome).Select(p => new
            {
                p.Id, p.Nome, p.Descricao, p.Preco, p.CategoriaId, Categoria = p.Categoria!.Nome, p.Ativo,
                IngredienteIds = p.Ingredientes.Select(i => i.Id),
                AdicionalIds = p.Adicionais.Select(a => a.Id),
            });
        });

        app.MapPost("/api/produtos", async (ProdutoReq req, AppDbContext db, Notificador n) =>
        {
            var p = new Produto();
            var erro = await Preencher(p, req, db);
            if (erro is not null) return Erro(erro);
            db.Produtos.Add(p);
            await db.SaveChangesAsync();
            n.Publicar("cardapio");
            return Results.Ok(new { p.Id });
        });

        app.MapPut("/api/produtos/{id:int}", async (int id, ProdutoReq req, AppDbContext db, Notificador n) =>
        {
            var p = await db.Produtos.Include(x => x.Ingredientes).Include(x => x.Adicionais).FirstOrDefaultAsync(x => x.Id == id);
            if (p is null) return Results.NotFound();
            var erro = await Preencher(p, req, db);
            if (erro is not null) return Erro(erro);
            await db.SaveChangesAsync();
            n.Publicar("cardapio");
            return Results.NoContent();
        });

        app.MapDelete("/api/produtos/{id:int}", async (int id, AppDbContext db, Notificador n) =>
        {
            var p = await db.Produtos.FindAsync(id);
            if (p is not null) { db.Produtos.Remove(p); await db.SaveChangesAsync(); }
            n.Publicar("cardapio");
            return Results.NoContent();
        });
    }

    private static async Task<string?> Preencher(Produto p, ProdutoReq req, AppDbContext db)
    {
        var nome = Limpar(req.Nome, 80);
        if (nome is null) return "Informe o nome do produto.";
        if (req.Preco < 0) return "O preço não pode ser negativo.";
        if (!await db.Categorias.AnyAsync(c => c.Id == req.CategoriaId)) return "Escolha uma categoria.";
        var ingIds = req.IngredienteIds ?? new();
        var adIds = req.AdicionalIds ?? new();
        p.Nome = nome;
        p.Descricao = Limpar(req.Descricao, 300);
        p.Preco = req.Preco;
        p.CategoriaId = req.CategoriaId;
        p.Ativo = req.Ativo;
        p.Ingredientes = await db.Ingredientes.Where(i => ingIds.Contains(i.Id)).ToListAsync();
        p.Adicionais = await db.Adicionais.Where(a => adIds.Contains(a.Id)).ToListAsync();
        return null;
    }
}
