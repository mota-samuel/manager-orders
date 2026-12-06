using Microsoft.EntityFrameworkCore;
using TiuDri.Web.Data;
using TiuDri.Web.Domain;
using TiuDri.Web.Impressao;
using TiuDri.Web.Infra;
using static TiuDri.Web.Endpoints.Comum;

namespace TiuDri.Web.Endpoints;

public static class ComandaEndpoints
{
    public record AbrirReq(TipoComanda Tipo, int? Mesa, string? Cliente);
    public record ItemReq(int ProdutoId, int Quantidade, string? Observacao, List<int>? SemIngredienteIds, List<int>? AdicionalIds);
    public record FecharReq(decimal Desconto, decimal TaxaServico, List<PagamentoInformado>? Pagamentos);
    public record CancelarReq(string? Motivo);

    public static void Mapear(WebApplication app)
    {
        var g = app.MapGroup("/api");

        g.MapGet("/painel", async (AppDbContext db) =>
        {
            var cfg = await db.Configuracoes.FirstAsync();
            var abertas = await Carregar(db).Where(c => c.Status == StatusComanda.Aberta).ToListAsync();
            return new
            {
                cfg.QuantidadeMesas,
                cfg.TaxaServicoPercentual,
                Comandas = abertas.OrderBy(c => c.AbertaEm).Select(Resumo),
            };
        });

        g.MapGet("/historico", async (DateOnly? data, AppDbContext db) =>
        {
            var dia = (data ?? DateOnly.FromDateTime(DateTime.Now)).ToDateTime(TimeOnly.MinValue);
            var fim = dia.AddDays(1);
            var lista = await Carregar(db).Where(c =>
                    (c.FechadaEm >= dia && c.FechadaEm < fim) || (c.CanceladaEm >= dia && c.CanceladaEm < fim))
                .ToListAsync();
            var fechadas = lista.Where(c => c.Status == StatusComanda.Fechada).ToList();
            return new
            {
                Data = DateOnly.FromDateTime(dia),
                TotalVendido = fechadas.Sum(c => c.Total),
                QtdFechadas = fechadas.Count,
                QtdCanceladas = lista.Count(c => c.Status == StatusComanda.Cancelada),
                PorForma = fechadas.SelectMany(c => c.Pagamentos).GroupBy(p => p.Forma)
                    .Select(x => new { Forma = x.Key, Total = x.Sum(p => p.Valor) }),
                Comandas = lista.OrderByDescending(c => c.FechadaEm ?? c.CanceladaEm).Select(Resumo),
            };
        });

        g.MapPost("/comandas", async (AbrirReq req, HttpContext ctx, AppDbContext db, Notificador n) =>
        {
            var erro = await ValidarLocal(req.Tipo, req.Mesa, db);
            if (erro is not null) return Erro(erro);
            var c = new Comanda
            {
                Tipo = req.Tipo,
                Mesa = req.Tipo == TipoComanda.Mesa ? req.Mesa : null,
                Cliente = Limpar(req.Cliente, 40),
                AbertaEm = DateTime.Now,
                AbertaPor = ctx.Atual().Nome,
            };
            db.Comandas.Add(c);
            await db.SaveChangesAsync();
            n.Publicar("comandas");
            return Results.Ok(Detalhe(c));
        });

        g.MapGet("/comandas/{id:int}", async (int id, AppDbContext db) =>
            await Carregar(db).FirstOrDefaultAsync(c => c.Id == id) is { } c ? Results.Ok(Detalhe(c)) : Results.NotFound());

        // Trocar mesa / tipo / nome do cliente.
        g.MapPut("/comandas/{id:int}", async (int id, AbrirReq req, AppDbContext db, Notificador n) =>
        {
            var c = await Carregar(db).FirstOrDefaultAsync(x => x.Id == id);
            if (c is null) return Results.NotFound();
            if (c.Status != StatusComanda.Aberta) return Erro("A comanda não está aberta.");
            var erro = await ValidarLocal(req.Tipo, req.Mesa, db);
            if (erro is not null) return Erro(erro);
            c.Tipo = req.Tipo;
            c.Mesa = req.Tipo == TipoComanda.Mesa ? req.Mesa : null;
            c.Cliente = Limpar(req.Cliente, 40);
            await db.SaveChangesAsync();
            n.Publicar("comandas");
            return Results.Ok(Detalhe(c));
        });

        g.MapPost("/comandas/{id:int}/itens", async (int id, ItemReq req, HttpContext ctx, AppDbContext db, Notificador n) =>
        {
            var c = await Carregar(db).FirstOrDefaultAsync(x => x.Id == id);
            if (c is null) return Results.NotFound();
            if (c.Status != StatusComanda.Aberta) return Erro("A comanda não está aberta.");
            var produto = await db.Produtos.Include(p => p.Ingredientes).Include(p => p.Adicionais)
                .FirstOrDefaultAsync(p => p.Id == req.ProdutoId);
            if (produto is null || !produto.Ativo) return Erro("Produto não encontrado.");

            var item = new ItemComanda
            {
                ProdutoId = produto.Id,
                NomeProduto = produto.Nome,
                PrecoUnitario = produto.Preco,
                LancadoEm = DateTime.Now,
                LancadoPor = ctx.Atual().Nome,
            };
            var erro = AplicarOpcoes(item, produto, req);
            if (erro is not null) return Erro(erro);
            c.Itens.Add(item);
            await db.SaveChangesAsync();
            n.Publicar("comandas");
            return Results.Ok(Detalhe(c));
        });

        g.MapPut("/comandas/{id:int}/itens/{itemId:int}", async (int id, int itemId, ItemReq req, HttpContext ctx,
            AppDbContext db, ServicoImpressao imp, Notificador n) =>
        {
            var c = await Carregar(db).FirstOrDefaultAsync(x => x.Id == id);
            var item = c?.Itens.FirstOrDefault(i => i.Id == itemId);
            if (c is null || item is null) return Results.NotFound();
            if (c.Status != StatusComanda.Aberta) return Erro("A comanda não está aberta.");
            if (item.Status == StatusItem.Cancelado) return Erro("Este item foi cancelado.");

            // Usa o produto atual só para validar as opções; nome e preço do item são mantidos.
            var produto = await db.Produtos.Include(p => p.Ingredientes).Include(p => p.Adicionais)
                .FirstOrDefaultAsync(p => p.Id == item.ProdutoId);
            if (produto is null) return Erro("O produto deste item foi excluído do cardápio; cancele o item e lance de novo.");

            var antes = Copiar(item);
            var erro = AplicarOpcoes(item, produto, req, manterPrecosDeAdicionais: antes.Adicionais);
            if (erro is not null) return Erro(erro);
            await db.SaveChangesAsync();
            n.Publicar("comandas");

            ResultadoImpressao? r = null;
            if (item.Status == StatusItem.Enviado && Mudou(antes, item))
            {
                var col = await imp.ColunasPara(TipoDocumento.AlteracaoCancelamento);
                r = await imp.Imprimir(TipoDocumento.AlteracaoCancelamento,
                    Documentos.Alteracao(c, antes, item, ctx.Atual().Nome, DateTime.Now, col));
            }
            return Results.Ok(new { comanda = Detalhe(c), impressao = r });
        });

        g.MapDelete("/comandas/{id:int}/itens/{itemId:int}", async (int id, int itemId, HttpContext ctx,
            AppDbContext db, ServicoImpressao imp, Notificador n) =>
        {
            var c = await Carregar(db).FirstOrDefaultAsync(x => x.Id == id);
            var item = c?.Itens.FirstOrDefault(i => i.Id == itemId);
            if (c is null || item is null) return Results.NotFound();
            if (c.Status != StatusComanda.Aberta) return Erro("A comanda não está aberta.");

            ResultadoImpressao? r = null;
            switch (item.Status)
            {
                case StatusItem.Pendente:
                    // Ainda não foi para a cozinha: some sem deixar rastro.
                    c.Itens.Remove(item);
                    db.ItensComanda.Remove(item);
                    await db.SaveChangesAsync();
                    break;
                case StatusItem.Enviado:
                    item.Status = StatusItem.Cancelado;
                    item.CanceladoEm = DateTime.Now;
                    item.CanceladoPor = ctx.Atual().Nome;
                    await db.SaveChangesAsync();
                    var col = await imp.ColunasPara(TipoDocumento.AlteracaoCancelamento);
                    r = await imp.Imprimir(TipoDocumento.AlteracaoCancelamento,
                        Documentos.Cancelamento(c, [item], ctx.Atual().Nome, DateTime.Now, col));
                    break;
            }
            n.Publicar("comandas");
            return Results.Ok(new { comanda = Detalhe(c), impressao = r });
        });

        g.MapPost("/comandas/{id:int}/enviar", async (int id, HttpContext ctx, AppDbContext db, ServicoImpressao imp, Notificador n) =>
        {
            var c = await Carregar(db).FirstOrDefaultAsync(x => x.Id == id);
            if (c is null) return Results.NotFound();
            if (c.Status != StatusComanda.Aberta) return Erro("A comanda não está aberta.");
            var pendentes = c.Itens.Where(i => i.Status == StatusItem.Pendente).OrderBy(i => i.Id).ToList();
            if (pendentes.Count == 0) return Erro("Não há itens novos para enviar.");

            var agora = DateTime.Now;
            foreach (var i in pendentes) { i.Status = StatusItem.Enviado; i.EnviadoEm = agora; }
            await db.SaveChangesAsync();
            n.Publicar("comandas");

            var col = await imp.ColunasPara(TipoDocumento.PedidoCozinha);
            var r = await imp.Imprimir(TipoDocumento.PedidoCozinha,
                Documentos.PedidoCozinha(c, pendentes, ctx.Atual().Nome, agora, col));
            return Results.Ok(new { comanda = Detalhe(c), impressao = r });
        });

        g.MapPost("/comandas/{id:int}/reimprimir", async (int id, HttpContext ctx, AppDbContext db, ServicoImpressao imp) =>
        {
            var c = await Carregar(db).FirstOrDefaultAsync(x => x.Id == id);
            if (c is null) return Results.NotFound();
            var enviados = c.Itens.Where(i => i.Status == StatusItem.Enviado).OrderBy(i => i.Id).ToList();
            if (enviados.Count == 0) return Erro("Nenhum item foi enviado para a cozinha ainda.");
            var col = await imp.ColunasPara(TipoDocumento.PedidoCozinha);
            var r = await imp.Imprimir(TipoDocumento.PedidoCozinha,
                Documentos.PedidoCozinha(c, enviados, ctx.Atual().Nome, DateTime.Now, col, reimpressao: true));
            return Results.Ok(new { impressao = r });
        });

        g.MapPost("/comandas/{id:int}/preconta", async (int id, HttpContext ctx, AppDbContext db, ServicoImpressao imp) =>
        {
            var c = await Carregar(db).FirstOrDefaultAsync(x => x.Id == id);
            if (c is null) return Results.NotFound();
            var cfg = await db.Configuracoes.FirstAsync();
            var col = await imp.ColunasPara(TipoDocumento.PreConta);
            var r = await imp.Imprimir(TipoDocumento.PreConta, Documentos.PreConta(c, cfg, ctx.Atual().Nome, DateTime.Now, col));
            return Results.Ok(new { impressao = r });
        });

        g.MapPost("/comandas/{id:int}/fechar", async (int id, FecharReq req, HttpContext ctx, AppDbContext db,
            ServicoImpressao imp, Notificador n) =>
        {
            var c = await Carregar(db).FirstOrDefaultAsync(x => x.Id == id);
            if (c is null) return Results.NotFound();
            if (c.Status != StatusComanda.Aberta) return Erro("A comanda não está aberta.");
            if (c.Itens.Any(i => i.Status == StatusItem.Pendente))
                return Erro("Há itens que ainda não foram enviados para a cozinha. Envie ou remova antes de fechar.");
            if (req.Desconto < 0 || req.TaxaServico < 0) return Erro("Desconto e taxa não podem ser negativos.");

            c.Desconto = Math.Round(req.Desconto, 2);
            c.TaxaServico = Math.Round(req.TaxaServico, 2);
            var calc = Fechamento.Calcular(c.Total, req.Pagamentos ?? new());
            if (!calc.Ok) return Erro(calc.Erro!);

            c.Pagamentos.AddRange(calc.Pagamentos);
            c.Troco = calc.Troco;
            c.Status = StatusComanda.Fechada;
            c.FechadaEm = DateTime.Now;
            c.FechadaPor = ctx.Atual().Nome;
            await db.SaveChangesAsync();
            n.Publicar("comandas");

            var cfg = await db.Configuracoes.FirstAsync();
            var col = await imp.ColunasPara(TipoDocumento.ComprovanteFechamento);
            var r = await imp.Imprimir(TipoDocumento.ComprovanteFechamento, Documentos.Comprovante(c, cfg, DateTime.Now, col));
            return Results.Ok(new { comanda = Detalhe(c), impressao = r });
        });

        g.MapPost("/comandas/{id:int}/comprovante", async (int id, AppDbContext db, ServicoImpressao imp) =>
        {
            var c = await Carregar(db).FirstOrDefaultAsync(x => x.Id == id);
            if (c is null) return Results.NotFound();
            if (c.Status != StatusComanda.Fechada) return Erro("A comanda não foi fechada.");
            var cfg = await db.Configuracoes.FirstAsync();
            var col = await imp.ColunasPara(TipoDocumento.ComprovanteFechamento);
            var r = await imp.Imprimir(TipoDocumento.ComprovanteFechamento,
                Documentos.Comprovante(c, cfg, DateTime.Now, col, reimpressao: true));
            return Results.Ok(new { impressao = r });
        });

        g.MapPost("/comandas/{id:int}/cancelar", async (int id, CancelarReq req, HttpContext ctx, AppDbContext db,
            ServicoImpressao imp, Notificador n) =>
        {
            var c = await Carregar(db).FirstOrDefaultAsync(x => x.Id == id);
            if (c is null) return Results.NotFound();
            if (c.Status != StatusComanda.Aberta) return Erro("A comanda não está aberta.");

            var agora = DateTime.Now;
            var nome = ctx.Atual().Nome;
            var enviados = c.Itens.Where(i => i.Status == StatusItem.Enviado).ToList();
            foreach (var i in c.Itens.Where(i => i.Status != StatusItem.Cancelado))
            {
                i.Status = StatusItem.Cancelado;
                i.CanceladoEm = agora;
                i.CanceladoPor = nome;
            }
            c.Status = StatusComanda.Cancelada;
            c.CanceladaEm = agora;
            c.CanceladaPor = nome;
            c.MotivoCancelamento = Limpar(req.Motivo, 200);
            await db.SaveChangesAsync();
            n.Publicar("comandas");

            ResultadoImpressao? r = null;
            if (enviados.Count > 0)
            {
                var col = await imp.ColunasPara(TipoDocumento.AlteracaoCancelamento);
                r = await imp.Imprimir(TipoDocumento.AlteracaoCancelamento,
                    Documentos.Cancelamento(c, enviados, nome, agora, col, c.MotivoCancelamento));
            }
            return Results.Ok(new { comanda = Detalhe(c), impressao = r });
        });
    }

    private static IQueryable<Comanda> Carregar(AppDbContext db) =>
        db.Comandas.Include(c => c.Itens).Include(c => c.Pagamentos).AsSplitQuery();

    private static async Task<string?> ValidarLocal(TipoComanda tipo, int? mesa, AppDbContext db)
    {
        if (tipo != TipoComanda.Mesa) return null;
        var qtd = (await db.Configuracoes.FirstAsync()).QuantidadeMesas;
        return mesa is null || mesa < 1 || mesa > qtd ? $"Escolha uma mesa entre 1 e {qtd}." : null;
    }

    private static string? AplicarOpcoes(ItemComanda item, Produto produto, ItemReq req,
        List<ItemAdicional>? manterPrecosDeAdicionais = null)
    {
        if (req.Quantidade < 1 || req.Quantidade > 99) return "Quantidade inválida.";
        // Listas nulas = manter como está (útil ao editar só quantidade/observação).
        var semIds = req.SemIngredienteIds;
        var adIds = req.AdicionalIds;
        if (semIds is not null && semIds.Except(produto.Ingredientes.Select(i => i.Id)).Any())
            return "Ingrediente não pertence a este produto.";
        if (adIds is not null && adIds.Except(produto.Adicionais.Select(a => a.Id)).Any())
            return "Adicional não disponível para este produto.";

        item.Quantidade = req.Quantidade;
        item.Observacao = Limpar(req.Observacao, 200);
        if (semIds is not null)
            item.SemIngredientes = produto.Ingredientes.Where(i => semIds.Contains(i.Id)).OrderBy(i => i.Nome)
                .Select(i => i.Nome).ToList();
        if (adIds is not null)
            item.Adicionais = produto.Adicionais.Where(a => adIds.Contains(a.Id)).OrderBy(a => a.Nome)
                .Select(a => new ItemAdicional
                {
                    Nome = a.Nome,
                    // Na edição, um adicional que já estava no item mantém o preço cobrado na época.
                    Preco = manterPrecosDeAdicionais?.FirstOrDefault(x => x.Nome == a.Nome)?.Preco ?? a.Preco,
                }).ToList();
        return null;
    }

    private static ItemComanda Copiar(ItemComanda i) => new()
    {
        Id = i.Id, NomeProduto = i.NomeProduto, PrecoUnitario = i.PrecoUnitario, Quantidade = i.Quantidade,
        Observacao = i.Observacao, SemIngredientes = i.SemIngredientes.ToList(),
        Adicionais = i.Adicionais.Select(a => new ItemAdicional { Nome = a.Nome, Preco = a.Preco }).ToList(),
        Status = i.Status,
    };

    private static bool Mudou(ItemComanda a, ItemComanda b) =>
        a.Quantidade != b.Quantidade || a.Observacao != b.Observacao
        || !a.SemIngredientes.SequenceEqual(b.SemIngredientes)
        || !a.Adicionais.Select(x => x.Nome).SequenceEqual(b.Adicionais.Select(x => x.Nome));

    private static object Resumo(Comanda c) => new
    {
        c.Id, c.Tipo, c.Mesa, c.Cliente, c.Status, c.Identificacao, c.AbertaEm, c.AbertaPor,
        c.FechadaEm, c.CanceladaEm, c.Total,
        QtdItens = c.ItensAtivos.Sum(i => i.Quantidade),
        QtdPendentes = c.Itens.Count(i => i.Status == StatusItem.Pendente),
        Pagamentos = c.Pagamentos.Select(p => new { p.Forma, p.Valor }),
    };

    private static object Detalhe(Comanda c) => new
    {
        c.Id, c.Tipo, c.Mesa, c.Cliente, c.Status, c.Identificacao,
        c.AbertaEm, c.AbertaPor, c.FechadaEm, c.FechadaPor, c.CanceladaEm, c.CanceladaPor, c.MotivoCancelamento,
        c.Subtotal, c.TaxaServico, c.Desconto, c.Total, c.Troco,
        Itens = c.Itens.OrderBy(i => i.Id).Select(i => new
        {
            i.Id, i.ProdutoId, i.NomeProduto, i.PrecoUnitario, i.Quantidade, i.Observacao,
            i.SemIngredientes, i.Adicionais, i.Status, i.LancadoEm, i.LancadoPor, i.EnviadoEm,
            i.CanceladoEm, i.CanceladoPor, i.Total,
        }),
        Pagamentos = c.Pagamentos.Select(p => new { p.Forma, p.Valor, p.ValorRecebido }),
    };
}
