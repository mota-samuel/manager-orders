using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace TiuDri.WebApi.Tests;

/// <summary>Testa o fluxo completo pela API: cadastro, pedido, cozinha, alteração, fechamento.</summary>
public class FluxoDePedidoTests(TiuDriApiFactory factory) : IClassFixture<TiuDriApiFactory>
{
    private const string GerenteDosTestes = "Gerente dos testes";
    private const string PinGerente = "9753";

    private async Task<HttpClient> ClienteIdentificado(string nome = "Ana")
    {
        // O computador do caixa também entra como pessoa: aqui, o gerente dos testes com PIN.
        var http = factory.CreateClient();
        var info = await Json(await http.GetAsync("/api/acesso"));
        if (info.GetProperty("precisaPrimeiroGerente").GetBoolean())
            await Json(await http.PostAsJsonAsync("/api/acesso/primeiro-gerente", new { nome = GerenteDosTestes, pin = PinGerente }));
        else
        {
            var id = info.GetProperty("pessoas").EnumerateArray().Single(p => p.GetProperty("nome").GetString() == GerenteDosTestes).GetProperty("id").GetInt32();
            await Json(await http.PostAsJsonAsync("/api/acesso/entrar", new { pessoaId = id, pin = PinGerente }));
        }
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
        // Celular sem cookie (o computador do caixa entra como "Caixa"; ver os testes de acesso).
        var r = await Remoto().GetAsync("/api/painel");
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
    public async Task Balcao_para_levar_com_um_item_para_comer_aqui()
    {
        var http = await ClienteIdentificado("Cris");
        var categoria = await Json(await http.PostAsJsonAsync("/api/categorias", new { nome = "Para viagem", ordem = 7 }));
        var produtoId = (await Json(await http.PostAsJsonAsync("/api/produtos", new
        {
            nome = "X-Egg", preco = 20, categoriaId = categoria.GetProperty("id").GetInt32(), ativo = true,
        }))).GetProperty("id").GetInt32();

        var c = await Json(await http.PostAsJsonAsync("/api/comandas", new { tipo = "Balcao", cliente = "Leo", consumo = "Levar" }));
        var id = c.GetProperty("id").GetInt32();
        Assert.Equal("Levar", c.GetProperty("consumo").GetString());

        await Json(await http.PostAsJsonAsync($"/api/comandas/{id}/itens", new { produtoId, quantidade = 1 }));
        c = await Json(await http.PostAsJsonAsync($"/api/comandas/{id}/itens", new { produtoId, quantidade = 1, consumo = "Aqui" }));
        Assert.Equal(["Levar", "Aqui"], c.GetProperty("itens").EnumerateArray().Select(i => i.GetProperty("consumo").GetString()));

        var painel = await Json(await http.GetAsync("/api/painel"));
        Assert.Contains(painel.GetProperty("comandas").EnumerateArray(),
            x => x.GetProperty("id").GetInt32() == id && x.GetProperty("consumo").GetString() == "Levar");

        // Mudar só a forma, sem nada na cozinha: nada a imprimir. Sem informar a forma, ela se mantém.
        var r = await Json(await http.PutAsJsonAsync($"/api/comandas/{id}", new { tipo = "Balcao", cliente = "Leo", consumo = "Retirada" }));
        Assert.Equal(JsonValueKind.Null, r.GetProperty("impressao").ValueKind);
        r = await Json(await http.PutAsJsonAsync($"/api/comandas/{id}", new { tipo = "Balcao", cliente = "Leonardo" }));
        Assert.Equal("Retirada", r.GetProperty("comanda").GetProperty("consumo").GetString());

        var envio = await Json(await http.PostAsync($"/api/comandas/{id}/enviar", null));
        Assert.Equal("Impresso", envio.GetProperty("impressao").GetProperty("status").GetString());
        var cupom = Directory.GetFiles(Path.Combine(factory.Pasta, "impressoes")).Select(File.ReadAllText).Last(t => t.Contains("Leonardo"));
        Assert.Contains("R E T I R A D A", cupom);   // letra grande sai espaçada no arquivo
        Assert.Contains(">> COMER AQUI", cupom);

        var invalido = await http.PostAsJsonAsync($"/api/comandas/{id}/itens", new { produtoId, quantidade = 1, consumo = 7 });
        Assert.Equal(HttpStatusCode.UnprocessableEntity, invalido.StatusCode);
    }

    [Fact]
    public async Task Duplo_tira_1_ou_os_2_hamburgueres_e_o_preco_acompanha()
    {
        var http = await ClienteIdentificado("Gil");
        var categoria = await Json(await http.PostAsJsonAsync("/api/categorias", new { nome = "Duplos", ordem = 6 }));
        var hamb = (await Json(await http.PostAsJsonAsync("/api/ingredientes", new { nome = "Hambúrguer", descontoAoTirar = 8 }))).GetProperty("id").GetInt32();
        var tomate = (await Json(await http.PostAsJsonAsync("/api/ingredientes", new { nome = "Tomate" }))).GetProperty("id").GetInt32();
        var produtoId = (await Json(await http.PostAsJsonAsync("/api/produtos", new
        {
            nome = "Hambúrguer Duplo", preco = 32, categoriaId = categoria.GetProperty("id").GetInt32(), ativo = true,
            ingredientes = new[] { new { ingredienteId = hamb, quantidade = 2 }, new { ingredienteId = tomate, quantidade = 1 } },
        }))).GetProperty("id").GetInt32();

        var noCardapio = (await Json(await http.GetAsync("/api/cardapio"))).EnumerateArray()
            .SelectMany(c => c.GetProperty("produtos").EnumerateArray()).First(p => p.GetProperty("id").GetInt32() == produtoId);
        var ingHamb = noCardapio.GetProperty("ingredientes").EnumerateArray().First(i => i.GetProperty("id").GetInt32() == hamb);
        Assert.Equal(2, ingHamb.GetProperty("quantidade").GetInt32());
        Assert.Equal(8m, ingHamb.GetProperty("descontoAoTirar").GetDecimal());

        var id = (await Json(await http.PostAsJsonAsync("/api/comandas", new { tipo = "Balcao", cliente = "Rui" }))).GetProperty("id").GetInt32();
        var c = await Json(await http.PostAsJsonAsync($"/api/comandas/{id}/itens", new { produtoId, quantidade = 1, semIngredienteIds = new[] { hamb } }));
        var item = c.GetProperty("itens")[0];
        Assert.Equal("1 de 2 Hambúrguer", item.GetProperty("semIngredientes")[0].GetString());
        Assert.Equal(24m, item.GetProperty("total").GetDecimal());

        var itemId = item.GetProperty("id").GetInt32();
        c = await Json(await http.PutAsJsonAsync($"/api/comandas/{id}/itens/{itemId}", new { produtoId, quantidade = 1, semIngredienteIds = new[] { hamb, hamb, tomate } }));
        item = c.GetProperty("comanda").GetProperty("itens")[0];
        Assert.Equal(16m, item.GetProperty("total").GetDecimal());
        Assert.Equal(2, item.GetProperty("retirados").EnumerateArray().First(r => r.GetProperty("nome").GetString() == "Hambúrguer").GetProperty("quantidade").GetInt32());

        var demais = await http.PutAsJsonAsync($"/api/comandas/{id}/itens/{itemId}", new { produtoId, quantidade = 1, semIngredienteIds = new[] { hamb, hamb, hamb } });
        Assert.Equal(HttpStatusCode.UnprocessableEntity, demais.StatusCode);

        // 2 ovos de adicional: cobra 2 vezes e a resposta traz a quantidade.
        var ovo = (await Json(await http.PostAsJsonAsync("/api/adicionais", new { nome = "Ovo extra", preco = 3, ativo = true }))).GetProperty("id").GetInt32();
        await http.PutAsJsonAsync($"/api/produtos/{produtoId}", new
        {
            nome = "Hambúrguer Duplo", preco = 32, categoriaId = categoria.GetProperty("id").GetInt32(), ativo = true,
            ingredientes = new[] { new { ingredienteId = hamb, quantidade = 2 }, new { ingredienteId = tomate, quantidade = 1 } },
            adicionalIds = new[] { ovo },
        });
        c = await Json(await http.PutAsJsonAsync($"/api/comandas/{id}/itens/{itemId}", new { produtoId, quantidade = 1, semIngredienteIds = new[] { hamb }, adicionalIds = new[] { ovo, ovo } }));
        item = c.GetProperty("comanda").GetProperty("itens")[0];
        Assert.Equal(2, item.GetProperty("adicionais")[0].GetProperty("quantidade").GetInt32());
        Assert.Equal(30m, item.GetProperty("total").GetDecimal());   // 32 − 8 + 2×3
    }

    private const string Pin = "4321";

    /// <summary>Caixa cadastra a pessoa; o celular escolhe o nome e entra (PIN ou aprovação do caixa).</summary>
    private async Task<(HttpClient Http, int Id, int PessoaId)> Celular(string nome, string nivel = "Equipe")
    {
        var caixa = await ClienteIdentificado("Caixa");
        var pessoaId = (await Json(await caixa.PostAsJsonAsync("/api/pessoas",
            new { nome, telefone = "(19) 98888-7777", nivel, pin = nivel == "Equipe" ? null : Pin }))).GetProperty("id").GetInt32();
        var http = Remoto();
        var r = await Json(await http.PostAsJsonAsync("/api/acesso/entrar", new { pessoaId, pin = nivel == "Equipe" ? null : Pin }));
        if (r.GetProperty("situacao").GetString() == "Pendente")
        {
            var pedido = (await Json(await caixa.GetAsync("/api/acessos/pendentes"))).EnumerateArray().Last(p => p.GetProperty("nome").GetString() == nome);
            (await caixa.PostAsync($"/api/acessos/{pedido.GetProperty("id").GetInt32()}/aprovar", null)).EnsureSuccessStatusCode();
        }
        return (http, (await Json(await http.GetAsync("/api/eu"))).GetProperty("id").GetInt32(), pessoaId);
    }

    private HttpClient Remoto()
    {
        var http = factory.CreateClient();
        http.DefaultRequestHeaders.Add(TiuDriApiFactory.Remoto, "1");
        return http;
    }

    [Fact]
    public async Task Garcom_so_usa_pedidos_e_o_computador_do_caixa_libera_caixa_ou_gerente()
    {
        var caixa = await ClienteIdentificado("Caixa");
        Assert.True((await Json(await caixa.GetAsync("/api/eu"))).GetProperty("gerente").GetBoolean());

        var (garcom, garcomId, leoId) = await Celular("Garçom Léo");
        var eu = await Json(await garcom.GetAsync("/api/eu"));
        Assert.False(eu.GetProperty("gerente").GetBoolean());

        // Tela de pedidos: liberada.
        Assert.Equal(HttpStatusCode.OK, (await garcom.GetAsync("/api/painel")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await garcom.GetAsync("/api/cardapio")).StatusCode);
        var id = (await Json(await garcom.PostAsJsonAsync("/api/comandas", new { tipo = "Balcao", cliente = "Bia" }))).GetProperty("id").GetInt32();

        // Gerência: bloqueada no servidor, não só escondida na tela.
        foreach (var rota in new[] { "/api/historico", "/api/config", "/api/produtos", "/api/impressoras", "/api/dispositivos", "/api/mesas/qrcodes", "/api/pessoas", "/api/acessos/pendentes" })
            Assert.Equal(HttpStatusCode.Forbidden, (await garcom.GetAsync(rota)).StatusCode);
        var fechar = await garcom.PostAsJsonAsync($"/api/comandas/{id}/fechar", new { desconto = 0, taxaServico = 0, pagamentos = Array.Empty<object>() });
        Assert.Equal(HttpStatusCode.Forbidden, fechar.StatusCode);
        Assert.Contains("caixa", await fechar.Content.ReadAsStringAsync());
        Assert.Equal(HttpStatusCode.Forbidden, (await garcom.PutAsJsonAsync($"/api/pessoas/{leoId}", new { nome = "Léo", nivel = "Gerente", pin = "1111" })).StatusCode);

        // Nível caixa (no cadastro da pessoa): recebe e fecha conta, mas o resto continua fechado.
        await Json(await caixa.PutAsJsonAsync($"/api/pessoas/{leoId}", new { nome = "Léo", nivel = "Caixa", ativa = true, pin = Pin }));
        eu = await Json(await garcom.GetAsync("/api/eu"));
        Assert.True(eu.GetProperty("caixa").GetBoolean());
        Assert.False(eu.GetProperty("gerente").GetBoolean());
        Assert.Equal("Léo", eu.GetProperty("nome").GetString());   // o aparelho segue o nome da pessoa
        fechar = await garcom.PostAsJsonAsync($"/api/comandas/{id}/fechar", new { desconto = 0, taxaServico = 0, pagamentos = Array.Empty<object>() });
        Assert.NotEqual(HttpStatusCode.Forbidden, fechar.StatusCode);   // passa da permissão (a comanda vazia é recusada pela regra)
        Assert.Equal(HttpStatusCode.OK, (await garcom.GetAsync("/api/historico")).StatusCode);   // caixa vê o histórico
        Assert.Equal(HttpStatusCode.Forbidden, (await garcom.GetAsync("/api/config")).StatusCode);
        var lista = await Json(await caixa.GetAsync("/api/dispositivos"));
        Assert.Contains(lista.EnumerateArray(), d => d.GetProperty("id").GetInt32() == garcomId && d.GetProperty("nivel").GetString() == "Caixa");

        // Nível gerente: o celular acessa tudo.
        await Json(await caixa.PutAsJsonAsync($"/api/pessoas/{leoId}", new { nome = "Léo", nivel = "Gerente", ativa = true }));
        Assert.True((await Json(await garcom.GetAsync("/api/eu"))).GetProperty("gerente").GetBoolean());
        Assert.Equal(HttpStatusCode.OK, (await garcom.GetAsync("/api/historico")).StatusCode);

        // Mas um celular gerente não promove outros nem cria caixa/gerente: isso é só no caixa.
        var (_, _, iviId) = await Celular("Garçonete Ivi");
        var promover = await garcom.PutAsJsonAsync($"/api/pessoas/{iviId}", new { nome = "Ivi", nivel = "Caixa", ativa = true, pin = "1234" });
        Assert.Equal(HttpStatusCode.Forbidden, promover.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await garcom.PostAsJsonAsync("/api/pessoas", new { nome = "Zé", nivel = "Gerente", pin = "1234" })).StatusCode);
        // Equipe ele cadastra.
        await Json(await garcom.PostAsJsonAsync("/api/pessoas", new { nome = "Zé", nivel = "Equipe" }));
        await caixa.DeleteAsync($"/api/comandas/{id}");
    }

    [Fact]
    public async Task Aparelho_novo_entra_com_pin_ou_aprovacao_do_caixa()
    {
        var caixa = await ClienteIdentificado("Caixa");

        // Ninguém entra digitando um nome qualquer, nem no computador do caixa.
        Assert.False((await factory.CreateClient().PostAsJsonAsync("/api/registrar", new { nome = "Intruso" })).IsSuccessStatusCode);
        // O computador do caixa sem ninguém logado entra como "Caixa": recebe e fecha conta, mas não é gerente.
        var pcLivre = factory.CreateClient();
        var euLivre = await Json(await pcLivre.GetAsync("/api/eu"));
        Assert.Equal("Caixa", euLivre.GetProperty("nome").GetString());
        Assert.True(euLivre.GetProperty("caixa").GetBoolean());
        Assert.False(euLivre.GetProperty("gerente").GetBoolean());
        Assert.Equal(HttpStatusCode.OK, (await pcLivre.GetAsync("/api/painel")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await pcLivre.GetAsync("/api/acessos/pendentes")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await pcLivre.GetAsync("/api/historico")).StatusCode);
        foreach (var rota in new[] { "/api/config", "/api/produtos", "/api/pessoas", "/api/dispositivos" })
            Assert.Equal(HttpStatusCode.Forbidden, (await pcLivre.GetAsync(rota)).StatusCode);
        // O token reservado do computador do caixa não serve num celular.
        var falso = Remoto();
        falso.DefaultRequestHeaders.Add("Cookie", "tiudri_aparelho=computador-do-caixa");
        Assert.Equal(HttpStatusCode.Unauthorized, (await falso.GetAsync("/api/eu")).StatusCode);
        await falso.PostAsync("/api/acesso/sair", null);   // e não apaga o "Caixa"
        Assert.Equal("Caixa", (await Json(await pcLivre.GetAsync("/api/eu"))).GetProperty("nome").GetString());
        // Primeiro gerente: só uma vez e só no computador do caixa.
        Assert.False((await Json(await factory.CreateClient().GetAsync("/api/acesso"))).GetProperty("precisaPrimeiroGerente").GetBoolean());
        Assert.Equal(HttpStatusCode.UnprocessableEntity,
            (await factory.CreateClient().PostAsJsonAsync("/api/acesso/primeiro-gerente", new { nome = "Outro", pin = "1111" })).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden,
            (await Remoto().PostAsJsonAsync("/api/acesso/primeiro-gerente", new { nome = "Outro", pin = "1111" })).StatusCode);
        Assert.Equal(HttpStatusCode.UnprocessableEntity,
            (await caixa.PostAsJsonAsync("/api/pessoas", new { nome = "Sem PIN", nivel = "Caixa" })).StatusCode);   // caixa precisa de PIN

        var duda = (await Json(await caixa.PostAsJsonAsync("/api/pessoas", new { nome = "Duda Gerente", nivel = "Gerente", pin = "2468" }))).GetProperty("id").GetInt32();
        var bia = (await Json(await caixa.PostAsJsonAsync("/api/pessoas", new { nome = "Bia Equipe", nivel = "Equipe", telefone = "19 97777-6666" }))).GetProperty("id").GetInt32();

        // A lista da tela de entrada: nomes e quem tem PIN (sem telefone).
        var info = await Json(await Remoto().GetAsync("/api/acesso"));
        Assert.False(info.GetProperty("local").GetBoolean());
        var pessoas = info.GetProperty("pessoas").EnumerateArray().ToList();
        Assert.True(pessoas.Single(p => p.GetProperty("id").GetInt32() == duda).GetProperty("temPin").GetBoolean());
        Assert.False(pessoas.Single(p => p.GetProperty("id").GetInt32() == bia).GetProperty("temPin").GetBoolean());
        Assert.DoesNotContain("97777", info.GetRawText());

        // Equipe: fica esperando; até aprovar, nada além da tela de espera.
        var celBia = Remoto();
        var r = await Json(await celBia.PostAsJsonAsync("/api/acesso/entrar", new { pessoaId = bia }));
        Assert.Equal("Pendente", r.GetProperty("situacao").GetString());
        Assert.Equal(HttpStatusCode.Unauthorized, (await celBia.GetAsync("/api/painel")).StatusCode);
        var pedido = (await Json(await caixa.GetAsync("/api/acessos/pendentes"))).EnumerateArray().Single(p => p.GetProperty("nome").GetString() == "Bia Equipe");
        Assert.True(pedido.GetProperty("podeAprovar").GetBoolean());

        // No computador do caixa a equipe entra direto (com o nome dela) e continua com acesso de caixa, não gerente.
        var pcEquipe = factory.CreateClient();
        Assert.Equal("Aprovado", (await Json(await pcEquipe.PostAsJsonAsync("/api/acesso/entrar", new { pessoaId = bia }))).GetProperty("situacao").GetString());
        var euPc = await Json(await pcEquipe.GetAsync("/api/eu"));
        Assert.True(euPc.GetProperty("local").GetBoolean());
        Assert.False(euPc.GetProperty("gerente").GetBoolean());
        Assert.True(euPc.GetProperty("caixa").GetBoolean());
        Assert.Equal("Bia Equipe", euPc.GetProperty("nome").GetString());
        Assert.Equal(HttpStatusCode.Forbidden, (await pcEquipe.GetAsync("/api/config")).StatusCode);
        // Gerente no computador do caixa: sem PIN, não entra direto.
        var pcSemPin = factory.CreateClient();
        Assert.Equal("Pendente", (await Json(await pcSemPin.PostAsJsonAsync("/api/acesso/entrar", new { pessoaId = duda }))).GetProperty("situacao").GetString());
        Assert.False((await Json(await pcSemPin.GetAsync("/api/eu"))).GetProperty("gerente").GetBoolean());   // segue como "Caixa"
        await pcSemPin.PostAsync("/api/acesso/sair", null);

        // Gerente pelo PIN: entra na hora. PIN errado conta tentativa.
        var celDuda = Remoto();
        var errado = await celDuda.PostAsJsonAsync("/api/acesso/entrar", new { pessoaId = duda, pin = "0000" });
        Assert.Equal(HttpStatusCode.UnprocessableEntity, errado.StatusCode);
        Assert.Contains("Restam 4", await errado.Content.ReadAsStringAsync());
        Assert.Equal("Aprovado", (await Json(await celDuda.PostAsJsonAsync("/api/acesso/entrar", new { pessoaId = duda, pin = "2468" }))).GetProperty("situacao").GetString());
        Assert.True((await Json(await celDuda.GetAsync("/api/eu"))).GetProperty("gerente").GetBoolean());

        // O gerente aprova a equipe pelo celular.
        Assert.Equal(HttpStatusCode.NoContent, (await celDuda.PostAsync($"/api/acessos/{pedido.GetProperty("id").GetInt32()}/aprovar", null)).StatusCode);
        Assert.Equal("Aprovado", (await Json(await celBia.GetAsync("/api/acesso/situacao"))).GetProperty("situacao").GetString());
        Assert.Equal(HttpStatusCode.OK, (await celBia.GetAsync("/api/painel")).StatusCode);
        Assert.Equal(HttpStatusCode.UnprocessableEntity, (await caixa.PostAsync($"/api/acessos/{pedido.GetProperty("id").GetInt32()}/aprovar", null)).StatusCode);

        // Mas pedido de gerente sem PIN só o computador do caixa aprova.
        var outroCel = Remoto();
        await Json(await outroCel.PostAsJsonAsync("/api/acesso/entrar", new { pessoaId = duda }));
        var pedidoGerente = (await Json(await celDuda.GetAsync("/api/acessos/pendentes"))).EnumerateArray().Single(p => p.GetProperty("nome").GetString() == "Duda Gerente");
        Assert.False(pedidoGerente.GetProperty("podeAprovar").GetBoolean());
        Assert.Equal(HttpStatusCode.Forbidden, (await celDuda.PostAsync($"/api/acessos/{pedidoGerente.GetProperty("id").GetInt32()}/aprovar", null)).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await caixa.PostAsync($"/api/acessos/{pedidoGerente.GetProperty("id").GetInt32()}/recusar", null)).StatusCode);
        Assert.Equal("Recusado", (await Json(await outroCel.GetAsync("/api/acesso/situacao"))).GetProperty("situacao").GetString());
        Assert.Equal(HttpStatusCode.Unauthorized, (await outroCel.GetAsync("/api/eu")).StatusCode);

        // 5 PINs errados bloqueiam o nome por alguns minutos, mesmo acertando depois.
        var chute = Remoto();
        for (var i = 0; i < 4; i++) await chute.PostAsJsonAsync("/api/acesso/entrar", new { pessoaId = duda, pin = $"111{i}" });
        var quinto = await chute.PostAsJsonAsync("/api/acesso/entrar", new { pessoaId = duda, pin = "1119" });
        Assert.Contains("bloqueado", await quinto.Content.ReadAsStringAsync());
        Assert.Equal(HttpStatusCode.UnprocessableEntity, (await chute.PostAsJsonAsync("/api/acesso/entrar", new { pessoaId = duda, pin = "2468" })).StatusCode);
        // Trocar o PIN no caixa desbloqueia.
        await Json(await caixa.PutAsJsonAsync($"/api/pessoas/{duda}", new { nome = "Duda Gerente", nivel = "Gerente", ativa = true, pin = "1357" }));
        Assert.Equal("Aprovado", (await Json(await chute.PostAsJsonAsync("/api/acesso/entrar", new { pessoaId = duda, pin = "1357" }))).GetProperty("situacao").GetString());

        // Desconectar: os aparelhos da pessoa saem (menos o de quem clicou).
        var desc = await Json(await celDuda.PostAsync($"/api/pessoas/{duda}/desconectar", null));
        Assert.True(desc.GetProperty("aparelhos").GetInt32() >= 1);
        Assert.Equal(HttpStatusCode.OK, (await celDuda.GetAsync("/api/eu")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await chute.GetAsync("/api/eu")).StatusCode);

        // Desativar a pessoa bloqueia os aparelhos dela; sair esquece o aparelho.
        await Json(await caixa.PutAsJsonAsync($"/api/pessoas/{bia}", new { nome = "Bia Equipe", nivel = "Equipe", ativa = false }));
        Assert.Equal(HttpStatusCode.Unauthorized, (await celBia.GetAsync("/api/eu")).StatusCode);
        Assert.DoesNotContain((await Json(await Remoto().GetAsync("/api/acesso"))).GetProperty("pessoas").EnumerateArray(),
            p => p.GetProperty("id").GetInt32() == bia);
        (await celDuda.PostAsync("/api/acesso/sair", null)).EnsureSuccessStatusCode();
        Assert.Equal(HttpStatusCode.Unauthorized, (await celDuda.GetAsync("/api/eu")).StatusCode);
    }

    [Fact]
    public async Task Cliente_do_balcao_paga_antes_e_o_pedido_sai_na_cozinha_com_pago()
    {
        var http = await ClienteIdentificado("Caixa");
        var categoria = await Json(await http.PostAsJsonAsync("/api/categorias", new { nome = "Pago antes", ordem = 10 }));
        var produtoId = (await Json(await http.PostAsJsonAsync("/api/produtos", new
        {
            nome = "Bauru Pago", preco = 20, categoriaId = categoria.GetProperty("id").GetInt32(), ativo = true,
        }))).GetProperty("id").GetInt32();
        var id = (await Json(await http.PostAsJsonAsync("/api/comandas", new { tipo = "Balcao", cliente = "Rafa Pagou", consumo = "Levar" }))).GetProperty("id").GetInt32();
        await Json(await http.PostAsJsonAsync($"/api/comandas/{id}/itens", new { produtoId, quantidade = 1 }));
        var pagamento = new[] { new { forma = "Dinheiro", valor = 50 } };

        // Sem pedir o envio junto, continua exigindo enviar antes.
        Assert.Equal(HttpStatusCode.UnprocessableEntity,
            (await http.PostAsJsonAsync($"/api/comandas/{id}/fechar", new { desconto = 0, taxaServico = 0, pagamentos = pagamento })).StatusCode);

        var r = await Json(await http.PostAsJsonAsync($"/api/comandas/{id}/fechar",
            new { desconto = 0, taxaServico = 0, pagamentos = pagamento, enviarPendentes = true }));
        Assert.Equal("Fechada", r.GetProperty("comanda").GetProperty("status").GetString());
        Assert.Equal(30m, r.GetProperty("comanda").GetProperty("troco").GetDecimal());
        Assert.NotEqual(JsonValueKind.Null, r.GetProperty("impressaoCozinha").ValueKind);
        Assert.All(r.GetProperty("comanda").GetProperty("itens").EnumerateArray(), i => Assert.Equal("Enviado", i.GetProperty("status").GetString()));

        var cozinha = Directory.GetFiles(Path.Combine(factory.Pasta, "impressoes")).Select(File.ReadAllText)
            .Last(t => t.Contains("BAURU PAGO") && t.Contains("Comanda #" + id));
        Assert.Contains("P A G O", cozinha);   // letra grande sai espaçada no arquivo de teste

        // Conta fechada, mas o lanche ainda está na cozinha: aparece na fila e pode ser marcado como pronto.
        var NaFila = async () => (await Json(await http.GetAsync("/api/cozinha"))).GetProperty("fila").EnumerateArray()
            .FirstOrDefault(p => p.GetProperty("comandaId").GetInt32() == id);
        Assert.True((await NaFila()).GetProperty("contaFechada").GetBoolean());

        var pronto = await Json(await http.PostAsync($"/api/comandas/{id}/pronto", null));
        Assert.All(pronto.GetProperty("itens").EnumerateArray(), i => Assert.NotEqual(JsonValueKind.Null, i.GetProperty("prontoEm").ValueKind));
        Assert.Equal(JsonValueKind.Undefined, (await NaFila()).ValueKind);
        Assert.Equal(HttpStatusCode.UnprocessableEntity, (await http.PostAsync($"/api/comandas/{id}/pronto", null)).StatusCode);
    }

    [Fact]
    public async Task Pagamento_com_pix_imprime_o_qr_com_o_valor()
    {
        var http = await ClienteIdentificado("Duda");
        await Json(await http.PutAsJsonAsync("/api/config/pix", new { tipo = "Celular", chave = "(19) 99999-0000", nome = "Tiu Dri", cidade = "Campinas" }));
        var categoria = await Json(await http.PostAsJsonAsync("/api/categorias", new { nome = "Pix", ordem = 9 }));
        var produtoId = (await Json(await http.PostAsJsonAsync("/api/produtos", new
        {
            nome = "Misto", preco = 12.5, categoriaId = categoria.GetProperty("id").GetInt32(), ativo = true,
        }))).GetProperty("id").GetInt32();
        var id = (await Json(await http.PostAsJsonAsync("/api/comandas", new { tipo = "Balcao", cliente = "Pixel" }))).GetProperty("id").GetInt32();
        await Json(await http.PostAsJsonAsync($"/api/comandas/{id}/itens", new { produtoId, quantidade = 2 }));

        var r = await Json(await http.PostAsJsonAsync($"/api/comandas/{id}/pix", new { valor = 25 }));
        Assert.Equal("Impresso", r.GetProperty("impressao").GetProperty("status").GetString());
        Assert.Equal(25m, r.GetProperty("cobranca").GetProperty("valor").GetDecimal());
        Assert.Contains("540525.00", r.GetProperty("cobranca").GetProperty("copiaECola").GetString());
        Assert.StartsWith("<svg", r.GetProperty("cobranca").GetProperty("svg").GetString()!.TrimStart());
        var cupom = Directory.GetFiles(Path.Combine(factory.Pasta, "impressoes")).Select(File.ReadAllText).Last(t => t.Contains("PAGAMENTO COM PIX"));
        Assert.Contains("Pixel", cupom);
        Assert.Contains("2x Misto", cupom);   // a conta sai junto com o QR

        // Fechar sem imprimir: a conta já saiu no cupom do Pix.
        await Json(await http.PostAsync($"/api/comandas/{id}/enviar", null));
        var antes = Directory.GetFiles(Path.Combine(factory.Pasta, "impressoes")).Length;
        var fechado = await Json(await http.PostAsJsonAsync($"/api/comandas/{id}/fechar", new
        {
            desconto = 0, taxaServico = 0, pagamentos = new[] { new { forma = "Pix", valor = 25 } }, imprimir = false,
        }));
        Assert.Equal(JsonValueKind.Null, fechado.GetProperty("impressao").ValueKind);
        Assert.Equal(antes, Directory.GetFiles(Path.Combine(factory.Pasta, "impressoes")).Length);
        id = (await Json(await http.PostAsJsonAsync("/api/comandas", new { tipo = "Balcao", cliente = "Pixel 2" }))).GetProperty("id").GetInt32();
        await Json(await http.PostAsJsonAsync($"/api/comandas/{id}/itens", new { produtoId, quantidade = 2 }));

        // Celular da equipe não cobra: é do caixa.
        var (garcom, _, _) = await Celular("Garçom Pix");
        Assert.Equal(HttpStatusCode.Forbidden, (await garcom.PostAsJsonAsync($"/api/comandas/{id}/pix", new { valor = 25 })).StatusCode);

        await Json(await http.PutAsJsonAsync("/api/config/pix", new { tipo = "Celular", chave = "" }));
        Assert.Equal(HttpStatusCode.UnprocessableEntity, (await http.PostAsJsonAsync($"/api/comandas/{id}/pix", new { valor = 25 })).StatusCode);
    }

    [Fact]
    public async Task Informa_os_enderecos_da_rede()
    {
        var http = await ClienteIdentificado("Edu");
        var r = await Json(await http.GetAsync("/api/config/rede"));
        Assert.StartsWith("http://tiudri.local", r.GetProperty("enderecoPeloNome").GetString());
        Assert.Equal(JsonValueKind.Array, r.GetProperty("enderecosPeloIp").ValueKind);
    }

    [Fact]
    public async Task Comanda_aberta_por_engano_e_descartada_so_se_vazia()
    {
        var http = await ClienteIdentificado("Caio");
        var id = (await Json(await http.PostAsJsonAsync("/api/comandas", new { tipo = "Mesa", mesa = 8 }))).GetProperty("id").GetInt32();
        Assert.Equal(HttpStatusCode.NoContent, (await http.DeleteAsync($"/api/comandas/{id}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await http.GetAsync($"/api/comandas/{id}")).StatusCode);

        var categoria = await Json(await http.PostAsJsonAsync("/api/categorias", new { nome = "Doces", ordem = 5 }));
        var produto = await Json(await http.PostAsJsonAsync("/api/produtos", new
        {
            nome = "Pudim", preco = 9, categoriaId = categoria.GetProperty("id").GetInt32(), ativo = true,
        }));
        id = (await Json(await http.PostAsJsonAsync("/api/comandas", new { tipo = "Mesa", mesa = 8 }))).GetProperty("id").GetInt32();
        await Json(await http.PostAsJsonAsync($"/api/comandas/{id}/itens", new { produtoId = produto.GetProperty("id").GetInt32(), quantidade = 1 }));
        Assert.Equal(HttpStatusCode.UnprocessableEntity, (await http.DeleteAsync($"/api/comandas/{id}")).StatusCode);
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

    [Fact]
    public async Task Cliente_pede_pelo_qr_code_e_atendente_confere()
    {
        var http = await ClienteIdentificado("Dani");
        var categoria = await Json(await http.PostAsJsonAsync("/api/categorias", new { nome = "Sanduíches", ordem = 4 }));
        var produto = await Json(await http.PostAsJsonAsync("/api/produtos", new
        {
            nome = "X-Egg", preco = 18, categoriaId = categoria.GetProperty("id").GetInt32(), ativo = true,
        }));
        var produtoId = produto.GetProperty("id").GetInt32();

        (await http.PutAsJsonAsync("/api/config/pedido-celular", new { ativo = true, wifiNome = "Loja" }))
            .EnsureSuccessStatusCode();

        var qrs = await Json(await http.GetAsync("/api/mesas/qrcodes"));
        Assert.StartsWith("<svg", qrs.GetProperty("wifiQrSvg").GetString());
        var url = qrs.GetProperty("mesas")[8].GetProperty("url").GetString()!;   // mesa 9
        var caminho = new Uri(url).AbsolutePath;                               // /m/9/xxxxxxxxxxxx
        var api = "/api/publico/mesas/" + caminho["/m/".Length..];

        // Cliente: celular sem cookie de aparelho
        var cliente = Remoto();
        Assert.Equal(HttpStatusCode.OK, (await cliente.GetAsync(caminho)).StatusCode);   // tela do cliente
        Assert.Equal(HttpStatusCode.NotFound, (await cliente.GetAsync("/api/publico/mesas/9/000000000000")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await cliente.GetAsync("/api/painel")).StatusCode);

        var mesa = await Json(await cliente.GetAsync(api));
        Assert.Equal(9, mesa.GetProperty("mesa").GetInt32());

        var conta = await Json(await cliente.PostAsJsonAsync($"{api}/pedido", new
        {
            nome = "Marcos", itens = new[] { new { produtoId, quantidade = 2, observacao = "sem gema mole" } },
        }));
        Assert.Equal(36m, conta.GetProperty("total").GetDecimal());
        Assert.Equal("Aguardando confirmação", conta.GetProperty("itens")[0].GetProperty("situacao").GetString());
        var demais = await cliente.PostAsJsonAsync($"{api}/pedido", new { itens = new[] { new { produtoId, quantidade = 11 } } });
        Assert.Equal(HttpStatusCode.BadRequest, demais.StatusCode);

        (await cliente.PostAsJsonAsync($"{api}/chamar", new { tipo = "Conta" })).EnsureSuccessStatusCode();
        (await cliente.PostAsJsonAsync($"{api}/chamar", new { tipo = "Conta" })).EnsureSuccessStatusCode();   // não duplica

        // Equipe: painel mostra o chamado e o pedido a conferir
        var painel = await Json(await http.GetAsync("/api/painel"));
        var chamado = Assert.Single(painel.GetProperty("chamados").EnumerateArray(), c => c.GetProperty("mesa").GetInt32() == 9);
        var comanda = Assert.Single(painel.GetProperty("comandas").EnumerateArray(),
            c => c.GetProperty("mesa").ValueKind == JsonValueKind.Number && c.GetProperty("mesa").GetInt32() == 9);
        Assert.Equal(1, comanda.GetProperty("qtdDoCliente").GetInt32());   // linhas de pedido, como os "não enviados"

        var envio = await Json(await http.PostAsync($"/api/comandas/{comanda.GetProperty("id").GetInt32()}/enviar", null));
        Assert.Equal("Impresso", envio.GetProperty("impressao").GetProperty("status").GetString());
        (await http.PostAsync($"/api/chamados/{chamado.GetProperty("id").GetInt32()}/atender", null)).EnsureSuccessStatusCode();

        mesa = await Json(await cliente.GetAsync(api));
        Assert.Equal("Confirmado", mesa.GetProperty("conta").GetProperty("itens")[0].GetProperty("situacao").GetString());
        Assert.Empty(mesa.GetProperty("chamados").EnumerateArray());

        // Desligou: o QR para de funcionar
        (await http.PutAsJsonAsync("/api/config/pedido-celular", new { ativo = false, codigoEquipe = "2580" })).EnsureSuccessStatusCode();
        Assert.Equal(HttpStatusCode.NotFound, (await cliente.GetAsync(api)).StatusCode);
    }
}
