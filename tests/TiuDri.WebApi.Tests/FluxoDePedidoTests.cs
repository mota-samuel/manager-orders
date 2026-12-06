using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace TiuDri.WebApi.Tests;

/// <summary>Testa o fluxo completo pela API: cadastro, pedido, cozinha, alteração, fechamento.</summary>
public class FluxoDePedidoTests(TiuDriApiFactory factory) : IClassFixture<TiuDriApiFactory>
{
    private async Task<HttpClient> ClienteIdentificado(string nome = "Ana")
    {
        var http = factory.CreateClient();
        (await http.PostAsJsonAsync("/api/registrar", new { nome })).EnsureSuccessStatusCode();
        // Cupons de teste vão para a pasta temporária, não para a pasta do projeto.
        (await http.PutAsJsonAsync("/api/impressoras/1", new
        {
            nome = "Teste (arquivo)", tipo = "Arquivo", destino = Path.Combine(factory.Pasta, "impressoes"), colunas = 48,
            removerAcentos = false, cortarPapel = true,
        })).EnsureSuccessStatusCode();
        return http;
    }

    private static async Task<JsonElement> Json(HttpResponseMessage r)
    {
        var texto = await r.Content.ReadAsStringAsync();
        Assert.True(r.IsSuccessStatusCode, $"{(int)r.StatusCode}: {texto}");
        return JsonDocument.Parse(texto).RootElement;
    }

    [Fact]
    public async Task Sem_identificacao_retorna_401()
    {
        var r = await factory.CreateClient().GetAsync("/api/painel");
        Assert.Equal(HttpStatusCode.Unauthorized, r.StatusCode);
    }

    [Fact]
    public async Task Pagina_inicial_vem_da_camada_presentation()
    {
        var r = await factory.CreateClient().GetAsync("/");
        Assert.Equal(HttpStatusCode.OK, r.StatusCode);
        Assert.Contains("Tiu Dri Lanches", await r.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Validacao_retorna_400_com_mensagem()
    {
        var http = await ClienteIdentificado();
        var r = await http.PostAsJsonAsync("/api/categorias", new { nome = "" });
        Assert.Equal(HttpStatusCode.BadRequest, r.StatusCode);
        Assert.Contains("Informe o nome", await r.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Fluxo_completo_de_mesa_com_pagamento_misto()
    {
        var http = await ClienteIdentificado();

        var categoria = await Json(await http.PostAsJsonAsync("/api/categorias", new { nome = "Lanches", ordem = 1 }));
        var cebola = await Json(await http.PostAsJsonAsync("/api/ingredientes", new { nome = "Cebola" }));
        var bacon = await Json(await http.PostAsJsonAsync("/api/adicionais", new { nome = "Bacon", preco = 4 }));
        var produto = await Json(await http.PostAsJsonAsync("/api/produtos", new
        {
            nome = "X-Salada", preco = 19.90, categoriaId = categoria.GetProperty("id").GetInt32(), ativo = true,
            ingredienteIds = new[] { cebola.GetProperty("id").GetInt32() },
            adicionalIds = new[] { bacon.GetProperty("id").GetInt32() },
        }));
        var produtoId = produto.GetProperty("id").GetInt32();

        var cardapio = await Json(await http.GetAsync("/api/cardapio"));
        Assert.Equal("X-Salada", cardapio[0].GetProperty("produtos")[0].GetProperty("nome").GetString());

        var comanda = await Json(await http.PostAsJsonAsync("/api/comandas", new { tipo = "Mesa", mesa = 2, cliente = "João" }));
        var id = comanda.GetProperty("id").GetInt32();

        comanda = await Json(await http.PostAsJsonAsync($"/api/comandas/{id}/itens", new
        {
            produtoId, quantidade = 2, observacao = "bem passado",
            semIngredienteIds = new[] { cebola.GetProperty("id").GetInt32() },
            adicionalIds = new[] { bacon.GetProperty("id").GetInt32() },
        }));
        Assert.Equal(47.80m, comanda.GetProperty("total").GetDecimal());
        var itemId = comanda.GetProperty("itens")[0].GetProperty("id").GetInt32();

        // Não fecha com item não enviado.
        var naoFecha = await http.PostAsJsonAsync($"/api/comandas/{id}/fechar", new { desconto = 0, taxaServico = 0, pagamentos = Array.Empty<object>() });
        Assert.Equal(HttpStatusCode.UnprocessableEntity, naoFecha.StatusCode);

        var envio = await Json(await http.PostAsync($"/api/comandas/{id}/enviar", null));
        Assert.Equal("Impresso", envio.GetProperty("impressao").GetProperty("status").GetString());

        // Alterar item já na cozinha imprime aviso.
        var edicao = await Json(await http.PutAsJsonAsync($"/api/comandas/{id}/itens/{itemId}", new { produtoId, quantidade = 1 }));
        Assert.Equal("Impresso", edicao.GetProperty("impressao").GetProperty("status").GetString());
        Assert.Equal(23.90m, edicao.GetProperty("comanda").GetProperty("total").GetDecimal());

        var fechamento = await Json(await http.PostAsJsonAsync($"/api/comandas/{id}/fechar", new
        {
            desconto = 0, taxaServico = 0,
            pagamentos = new object[] { new { forma = "Pix", valor = 10 }, new { forma = "Dinheiro", valor = 20 } },
        }));
        Assert.Equal("Fechada", fechamento.GetProperty("comanda").GetProperty("status").GetString());
        Assert.Equal(6.10m, fechamento.GetProperty("comanda").GetProperty("troco").GetDecimal());

        var historico = await Json(await http.GetAsync("/api/historico"));
        Assert.True(historico.GetProperty("totalVendido").GetDecimal() >= 23.90m);

        var cupons = Directory.GetFiles(Path.Combine(factory.Pasta, "impressoes")).Select(File.ReadAllText).ToList();
        Assert.Contains(cupons, c => c.Contains("2x X-SALADA") && c.Contains("SEM: Cebola"));
        Assert.Contains(cupons, c => c.Contains("A L T E R A Ç Ã O"));
        Assert.Contains(cupons, c => c.Contains("TROCO") && c.Contains("R$ 6,10"));
    }

    [Fact]
    public async Task Cancelar_comanda_com_itens_na_cozinha_imprime_aviso()
    {
        var http = await ClienteIdentificado("Bia");
        var categoria = await Json(await http.PostAsJsonAsync("/api/categorias", new { nome = "Bebidas", ordem = 2 }));
        var produto = await Json(await http.PostAsJsonAsync("/api/produtos", new
        {
            nome = "Suco", preco = 8, categoriaId = categoria.GetProperty("id").GetInt32(), ativo = true,
        }));
        var comanda = await Json(await http.PostAsJsonAsync("/api/comandas", new { tipo = "Balcao", cliente = "Zé" }));
        var id = comanda.GetProperty("id").GetInt32();
        await Json(await http.PostAsJsonAsync($"/api/comandas/{id}/itens", new { produtoId = produto.GetProperty("id").GetInt32(), quantidade = 1 }));
        await Json(await http.PostAsync($"/api/comandas/{id}/enviar", null));

        var r = await Json(await http.PostAsJsonAsync($"/api/comandas/{id}/cancelar", new { motivo = "desistiu" }));
        Assert.Equal("Cancelada", r.GetProperty("comanda").GetProperty("status").GetString());
        Assert.Equal("Impresso", r.GetProperty("impressao").GetProperty("status").GetString());
    }

    [Fact]
    public async Task Cada_um_paga_o_seu_e_o_resto_fecha_a_conta()
    {
        var http = await ClienteIdentificado("Caio");
        var categoria = await Json(await http.PostAsJsonAsync("/api/categorias", new { nome = "Porções", ordem = 3 }));
        var produto = await Json(await http.PostAsJsonAsync("/api/produtos", new
        {
            nome = "Batata", preco = 20, categoriaId = categoria.GetProperty("id").GetInt32(), ativo = true,
        }));
        var produtoId = produto.GetProperty("id").GetInt32();
        var id = (await Json(await http.PostAsJsonAsync("/api/comandas", new { tipo = "Mesa", mesa = 7 }))).GetProperty("id").GetInt32();
        await Json(await http.PostAsJsonAsync($"/api/comandas/{id}/itens", new { produtoId, quantidade = 1 }));
        var comanda = await Json(await http.PostAsJsonAsync($"/api/comandas/{id}/itens", new { produtoId, quantidade = 2 }));
        await Json(await http.PostAsync($"/api/comandas/{id}/enviar", null));
        var primeiro = comanda.GetProperty("itens")[0].GetProperty("id").GetInt32();

        var pre = await Json(await http.PostAsync($"/api/comandas/{id}/preconta?pessoas=3", null));
        Assert.Equal("Impresso", pre.GetProperty("impressao").GetProperty("status").GetString());
        Assert.Equal(HttpStatusCode.BadRequest, (await http.PostAsync($"/api/comandas/{id}/preconta?pessoas=0", null)).StatusCode);

        var r = await Json(await http.PostAsJsonAsync($"/api/comandas/{id}/receber-itens", new
        {
            itemIds = new[] { primeiro }, desconto = 0, taxaServico = 0,
            pagamentos = new[] { new { forma = "Dinheiro", valor = 50 } },
        }));
        Assert.Equal(30m, r.GetProperty("recebimento").GetProperty("troco").GetDecimal());
        Assert.Equal("Aberta", r.GetProperty("comanda").GetProperty("status").GetString());
        Assert.Equal(40m, r.GetProperty("comanda").GetProperty("restante").GetDecimal());
        Assert.Equal("Impresso", r.GetProperty("impressao").GetProperty("status").GetString());

        var fim = await Json(await http.PostAsJsonAsync($"/api/comandas/{id}/fechar", new
        {
            desconto = 0, taxaServico = 0, pagamentos = new[] { new { forma = "Pix", valor = 40 } },
        }));
        Assert.Equal("Fechada", fim.GetProperty("comanda").GetProperty("status").GetString());
        Assert.Equal(60m, fim.GetProperty("comanda").GetProperty("total").GetDecimal());
    }
}
