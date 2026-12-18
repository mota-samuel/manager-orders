<#
  Cadastra o cardápio do Tiu Dri Lanches (versão de 2026) no sistema.

  Como usar:
    1. Deixe o sistema rodando (serviço do Windows, TiuDriLanches.exe ou F5 no Visual Studio).
    2. Clique com o botão direito neste arquivo → "Executar com o PowerShell".
       Ou, num terminal:  powershell -ExecutionPolicy Bypass -File .\importar-cardapio.ps1
       Se o sistema estiver em outro computador:  ... -File .\importar-cardapio.ps1 -Url http://192.168.0.10:5000

  Pode rodar mais de uma vez: o que já existe (mesmo nome) é mantido e não é duplicado.
  Para mudar algo depois, use a tela Cardápio do sistema.

  Usa a API do sistema (as mesmas regras das telas): pede o nome e o PIN de um gerente
  (ou passe -Gerente "Nome" -Pin 1234). Numa instalação nova, abra o sistema antes e cadastre o primeiro gerente.
#>
param(
    [string]$Url = "http://localhost:5000",
    [string]$Gerente,
    [string]$Pin
)

$ErrorActionPreference = "Stop"

# ---------------------------------------------------------------------------------------------
# CARDÁPIO
# Lanches: código, nome, descrição (como no cardápio), preço e ingredientes que o cliente pode tirar.
# "2x Hambúrguer" = o lanche leva 2 (o cliente pode tirar 1 ou os 2).
# ---------------------------------------------------------------------------------------------

$lanches = [ordered]@{
    "Lanches de Hambúrguer" = @(
        @("02", "Hambúrguer Duplo", "2 hambúrgueres, 2 ovos, presunto, queijo e tomate", 32.00, @("2x Hambúrguer", "2x Ovo", "Presunto", "Queijo", "Tomate")),
        @("03", "X-Bacon", "Hambúrguer, bacon, presunto, queijo, milho e tomate", 30.00, @("Hambúrguer", "Bacon", "Presunto", "Queijo", "Milho", "Tomate")),
        @("04", "X-Egg", "Hambúrguer, 2 ovos, presunto, queijo, tomate e alface", 30.00, @("Hambúrguer", "2x Ovo", "Presunto", "Queijo", "Tomate", "Alface")),
        @("05", "X-Salada", "Hambúrguer, presunto, queijo, milho, batata palha, tomate e alface", 27.00, @("Hambúrguer", "Presunto", "Queijo", "Milho", "Batata palha", "Tomate", "Alface")),
        @("06", "X-Burguer", "Hambúrguer, 2 queijos e tomate", 20.00, @("Hambúrguer", "2x Queijo", "Tomate")),
        @("29", "K-Burguer", "Hambúrguer, salsicha, bacon, presunto, queijo, milho e tomate", 32.00, @("Hambúrguer", "Salsicha", "Bacon", "Presunto", "Queijo", "Milho", "Tomate")),
        @("30", "Duplo Cheddar", "2 hambúrgueres, bacon, 2 fatias de queijo e cheddar", 37.00, @("2x Hambúrguer", "Bacon", "2x Queijo", "Cheddar"))
    )
    "Lanches de Frango" = @(
        @("08", "Frangão", "Frango, 2 ovos, presunto, queijo, bacon, cheddar ou catupiry", 37.00, @("Frango", "2x Ovo", "Presunto", "Queijo", "Bacon", "Cheddar", "Catupiry")),
        @("09", "X-Frango", "Frango, bacon, ovo, presunto, queijo e tomate", 32.00, @("Frango", "Bacon", "Ovo", "Presunto", "Queijo", "Tomate")),
        @("10", "X-Frango Catupiry", "Frango, catupiry, bacon, batata palha e milho", 32.00, @("Frango", "Catupiry", "Bacon", "Batata palha", "Milho")),
        @("11", "Franguinho", "Frango, presunto, queijo, tomate e alface", 27.00, @("Frango", "Presunto", "Queijo", "Tomate", "Alface"))
    )
    "Lanches Lights" = @(
        @("23", "Misto Quente", "Tomate, 3 fatias de presunto e 3 fatias de queijo", 20.00, @("Tomate", "Presunto", "Queijo")),
        @("24", "Vegetariano", "Ovo, queijo, catupiry, milho, batata palha, alface e tomate", 20.00, @("Ovo", "Queijo", "Catupiry", "Milho", "Batata palha", "Alface", "Tomate")),
        @("26", "Americano", "2 ovos, 2 fatias de presunto, 2 fatias de queijo, tomate e alface", 26.00, @("Ovo", "Presunto", "Queijo", "Tomate", "Alface"))
    )
    "Lanches de Carne" = @(
        @("13", "Bauru", "Contra-filé, queijo e tomate", 38.00, @("Contra-filé", "Queijo", "Tomate")),
        @("14", "Alcatra", "Alcatra, ovo, presunto, queijo, tomate e milho", 42.00, @("Alcatra", "Ovo", "Presunto", "Queijo", "Tomate", "Milho")),
        @("27", "Pernil", "Pernil, bacon, queijo e vinagrete", 35.00, @("Pernil", "Bacon", "Queijo", "Vinagrete")),
        @("28", "Linguiça Caseira", "Linguiça caseira, ovo, presunto, queijo, tomate e alface", 35.00, @("Linguiça caseira", "Ovo", "Presunto", "Queijo", "Tomate", "Alface"))
    )
    "Lanches Especiais" = @(
        @("F1", "X-Picanha", "Picanha, ovo, presunto, queijo, milho e tomate", 55.00, @("Picanha", "Ovo", "Presunto", "Queijo", "Milho", "Tomate")),
        @("F2", "X-Mignon", "Mignon, queijo, catupiry, milho e tomate", 55.00, @("Mignon", "Queijo", "Catupiry", "Milho", "Tomate")),
        @("F3", "X-Diferente", "2 hambúrgueres caseiros, 2 queijos, doritos, catupiry e cheddar", 40.00, @("Hambúrguer", "Queijo", "Doritos", "Catupiry", "Cheddar"))
    )
    "Lanches Mix" = @(
        @("01", "X-Tudo", "Hambúrguer, frango, presunto, calabresa, bacon, ovo, queijo, cheddar, catupiry, batata palha, milho e tomate", 47.00, @("Hambúrguer", "Frango", "Presunto", "Calabresa", "Bacon", "Ovo", "Queijo", "Cheddar", "Catupiry", "Batata palha", "Milho", "Tomate")),
        @("12", "Big Bom", "Hambúrguer, frango, ovo, presunto, queijo, catupiry e milho", 37.00, @("Hambúrguer", "Frango", "Ovo", "Presunto", "Queijo", "Catupiry", "Milho")),
        @("15", "Bix Mix", "Alcatra, frango, ovo, presunto, queijo, milho e tomate", 50.00, @("Alcatra", "Frango", "Ovo", "Presunto", "Queijo", "Milho", "Tomate")),
        @("25", "Sensação", "Frango, calabresa, queijo, batata palha, catupiry, cheddar e milho", 37.00, @("Frango", "Calabresa", "Queijo", "Batata palha", "Catupiry", "Cheddar", "Milho"))
    )
    "Lanches de Calabresa" = @(
        @("16", "Calabresa Especial", "Calabresa, hambúrguer, ovo, presunto, queijo e tomate", 34.00, @("Calabresa", "Hambúrguer", "Ovo", "Presunto", "Queijo", "Tomate")),
        @("17", "Calabresa Simples", "Calabresa, ovo, presunto, queijo e tomate", 30.00, @("Calabresa", "Ovo", "Presunto", "Queijo", "Tomate"))
    )
    "Cachorro-Quente" = @(
        @("07", "Cachorro Simples", "Salsicha, batata palha e milho", 15.00, @("Salsicha", "Batata palha", "Milho")),
        @("18", "Cachorro Completo", "Salsicha, bacon, milho, batata palha, alface e tomate", 20.00, @("Salsicha", "Bacon", "Milho", "Batata palha", "Alface", "Tomate")),
        @("19", "Cachorro Especial", "Salsicha, calabresa, milho, cheddar, batata palha e tomate", 27.00, @("Salsicha", "Calabresa", "Milho", "Cheddar", "Batata palha", "Tomate")),
        @("20", "X-Dog", "Salsicha, frango, queijo, catupiry, batata palha, milho e tomate", 28.00, @("Salsicha", "Frango", "Queijo", "Catupiry", "Batata palha", "Milho", "Tomate")),
        @("21", "Big Dog", "2 salsichas, presunto, queijo, catupiry, batata palha, cheddar, milho e tomate", 27.00, @("Salsicha", "Presunto", "Queijo", "Catupiry", "Batata palha", "Cheddar", "Milho", "Tomate")),
        @("22", "Cachorrão", "2 salsichas, frango, bacon, catupiry, batata palha, milho e tomate", 30.00, @("Salsicha", "Frango", "Bacon", "Catupiry", "Batata palha", "Milho", "Tomate"))
    )
}

# Porções: cada tamanho é um produto (nome, descrição, preço).
$porcoes = @(
    @("Batata - inteira", $null, 50.00),
    @("Batata - meia", $null, 35.00),
    @("Calabresa - inteira", $null, 55.00),
    @("Calabresa - meia", $null, 35.00),
    @("Polenta - inteira", $null, 45.00),
    @("Polenta - meia", $null, 30.00),
    @("Alcatra - inteira", "600 g", 80.00),
    @("Alcatra - meia", "400 g", 50.00),
    @("Contra-filé - inteira", "600 g", 80.00),
    @("Contra-filé - meia", "400 g", 50.00),
    @("Filé de frango - inteira", $null, 55.00),
    @("Filé de frango - meia", $null, 35.00)
)

$bebidas = @(
    @("Coca-Cola lata 350 ml", 6.00),
    @("Coca-Cola Zero lata 350 ml", 6.00),
    @("Guaraná Antarctica lata 350 ml", 6.00),
    @("Fanta Laranja lata 350 ml", 6.00),
    @("Fanta Uva lata 350 ml", 6.00),
    @("Sprite lata 350 ml", 6.00),
    @("Água Tônica Antarctica lata 350 ml", 6.00),
    @("Schweppes lata 350 ml", 6.00),
    @("Coca-Cola 600 ml", 10.00),
    @("Coca-Cola Zero 600 ml", 10.00),
    @("Guaraná Antarctica 600 ml", 10.00),
    @("Fanta Laranja 600 ml", 10.00),
    @("Sprite 600 ml", 10.00),
    @("Coca-Cola 2 L", 18.00),
    @("Guaraná Antarctica 2 L", 16.00),
    @("Fanta Laranja 2 L", 16.00),
    @("Fanta Uva 2 L", 16.00),
    @("Sprite 2 L", 16.00),
    @("Xereta 2 L", 12.00),
    @("Água com gás 500 ml", 5.00),
    @("Água sem gás 500 ml", 4.00),
    @("Água 1,5 L", 7.00)
)

# Adicionais pagos: valem para todos os lanches (não para porções e bebidas).
$adicionais = @(
    @("Bacon", 9.00),
    @("Doritos", 9.00),
    @("Calabresa", 9.00),
    @("Frango", 9.00),
    @("Linguiça caseira", 14.00),
    @("Hambúrguer caseiro", 10.00),
    @("Hambúrguer industrializado", 8.00),
    @("Pernil", 14.00),
    @("Contra-filé", 19.00),
    @("Alcatra", 19.00),
    @("Ovo", 3.50),
    @("Salsicha", 3.50),
    @("Cheddar", 8.00),
    @("Catupiry", 8.00),
    @("Presunto", 4.50),
    @("Queijo", 4.50),
    @("Milho", 3.00),
    @("Alface", 3.00),
    @("Tomate", 3.00),
    @("Batata palha", 3.00)
)

# Valor de cada ingrediente numa troca (tirar um e colocar outro): o mesmo preço do adicional de
# mesmo nome. Os que não estão aqui nem nos adicionais (Picanha, Mignon, Vinagrete) ficam sem valor
# e o atendente avalia na hora.
$valorTrocaExtra = @{
    "Hambúrguer" = 8.00   # mesmo valor do adicional "Hambúrguer industrializado"
}

# ---------------------------------------------------------------------------------------------
# IMPORTAÇÃO (não precisa mexer daqui para baixo)
# ---------------------------------------------------------------------------------------------

$Url = $Url.TrimEnd("/")
$sessao = New-Object Microsoft.PowerShell.Commands.WebRequestSession

function Chamar([string]$metodo, [string]$caminho, $dados) {
    $parametros = @{ Method = $metodo; Uri = "$Url$caminho"; WebSession = $script:sessao; UseBasicParsing = $true }
    if ($null -ne $dados) {
        $json = ConvertTo-Json $dados -Depth 5 -Compress
        $parametros.Body = [System.Text.Encoding]::UTF8.GetBytes($json)
        $parametros.ContentType = "application/json; charset=utf-8"
    }
    try {
        return Invoke-RestMethod @parametros
    } catch {
        $detalhe = $_.ErrorDetails.Message
        if (-not $detalhe) { $detalhe = $_.Exception.Message }
        try { $j = $detalhe | ConvertFrom-Json; if ($j.erro) { $detalhe = $j.erro } } catch { }
        throw "Erro em $metodo $caminho : $detalhe"
    }
}


# Entra como um gerente cadastrado (nome + PIN), igual à tela. No fim, sai: não sobra aparelho na lista.
function EntrarComoGerente {
    $info = Chamar "GET" "/api/acesso" $null
    if ($info.precisaPrimeiroGerente) { throw "Nenhum gerente cadastrado. Abra o sistema neste computador e cadastre o primeiro gerente." }
    if (-not $script:Gerente) { $script:Gerente = Read-Host "Nome do gerente" }
    $pessoa = @($info.pessoas | ForEach-Object { $_ }) |
        Where-Object { $_.nome.Trim().ToLowerInvariant() -eq $script:Gerente.Trim().ToLowerInvariant() } | Select-Object -First 1
    if (-not $pessoa) { throw "Não encontrei '$($script:Gerente)' entre as pessoas cadastradas." }
    if (-not $pessoa.temPin) { throw "'$($pessoa.nome)' não tem PIN: use um gerente." }
    if (-not $script:Pin) {
        $seguro = Read-Host "PIN de $($pessoa.nome)" -AsSecureString
        $script:Pin = [Runtime.InteropServices.Marshal]::PtrToStringBSTR([Runtime.InteropServices.Marshal]::SecureStringToBSTR($seguro))
    }
    $null = Chamar "POST" "/api/acesso/entrar" @{ pessoaId = $pessoa.id; pin = $script:Pin }
    if (-not (Chamar "GET" "/api/eu" $null).gerente) { throw "'$($pessoa.nome)' não é gerente." }
}

function Sair { try { $null = Chamar "POST" "/api/acesso/sair" $null } catch { } }

function Chave([string]$nome) { return (SemQtd $nome).Trim().ToLowerInvariant() }

# "2x Hambúrguer" -> "Hambúrguer" e 2
function SemQtd([string]$nome) { return ($nome -replace '^\s*\d+\s*x\s+', '') }
function Qtd([string]$nome) { if ($nome -match '^\s*(\d+)\s*x\s+') { return [int]$Matches[1] } return 1 }

function Composicao($mapa, $nomes) {
    $lista = @()
    foreach ($n in $nomes) {
        if (-not $mapa.ContainsKey((Chave $n))) { throw "Não encontrei '$n' no cadastro." }
        $lista += @{ ingredienteId = [int]$mapa[(Chave $n)]; quantidade = (Qtd $n) }
    }
    return , $lista
}

function Mapa($lista) {
    $m = @{}
    foreach ($x in $lista) { $m[(Chave $x.nome)] = $x.id }
    return $m
}

function Ids($mapa, $nomes) {
    $ids = @()
    foreach ($n in $nomes) {
        if (-not $mapa.ContainsKey((Chave $n))) { throw "Não encontrei '$n' no cadastro." }
        $ids += [int]$mapa[(Chave $n)]
    }
    return , $ids
}

try {
    Write-Host "Conectando em $Url ..."
    EntrarComoGerente

    $criados = @{ categorias = 0; ingredientes = 0; valoresTroca = 0; adicionais = 0; produtos = 0 }

    # Categorias, na ordem do cardápio.
    $categorias = Mapa (Chamar "GET" "/api/categorias" $null)
    $nomesCategorias = @($lanches.Keys) + @("Porções", "Bebidas")
    $ordem = 0
    foreach ($nome in $nomesCategorias) {
        $ordem++
        if (-not $categorias.ContainsKey((Chave $nome))) {
            $r = Chamar "POST" "/api/categorias" @{ nome = $nome; ordem = $ordem; ativo = $true; bebida = ($nome -eq "Bebidas") }
            $categorias[(Chave $nome)] = $r.id
            $criados.categorias++
        }
    }

    # Ingredientes (retiráveis): todos os que aparecem nos lanches, com o valor na troca.
    $valorTroca = @{}
    foreach ($a in $adicionais) { $valorTroca[(Chave $a[0])] = $a[1] }
    foreach ($k in $valorTrocaExtra.Keys) { $valorTroca[(Chave $k)] = $valorTrocaExtra[$k] }

    $listaIngredientes = Chamar "GET" "/api/ingredientes" $null
    $ingredientes = Mapa $listaIngredientes
    $semValor = @{}
    foreach ($x in $listaIngredientes) { if ($null -eq $x.valorTroca) { $semValor[(Chave $x.nome)] = $x } }
    foreach ($grupo in $lanches.Values) {
        foreach ($l in $grupo) {
            foreach ($nome in $l[4]) {
                $valor = $valorTroca[(Chave $nome)]
                if (-not $ingredientes.ContainsKey((Chave $nome))) {
                    $r = Chamar "POST" "/api/ingredientes" @{ nome = (SemQtd $nome); valorTroca = $valor }
                    $ingredientes[(Chave $nome)] = $r.id
                    $criados.ingredientes++
                } elseif ($semValor.ContainsKey((Chave $nome)) -and $null -ne $valor) {
                    # Já existia sem valor de troca (importação antiga): completa o valor.
                    $x = $semValor[(Chave $nome)]
                    $null = Chamar "PUT" "/api/ingredientes/$($x.id)" @{ nome = $x.nome; valorTroca = $valor }
                    $semValor.Remove((Chave $nome))
                    $criados.valoresTroca++
                }
            }
        }
    }

    # Adicionais pagos.
    $mapaAdicionais = Mapa (Chamar "GET" "/api/adicionais" $null)
    foreach ($a in $adicionais) {
        if (-not $mapaAdicionais.ContainsKey((Chave $a[0]))) {
            $r = Chamar "POST" "/api/adicionais" @{ nome = $a[0]; preco = $a[1]; ativo = $true }
            $mapaAdicionais[(Chave $a[0])] = $r.id
            $criados.adicionais++
        }
    }
    $todosAdicionais = Ids $mapaAdicionais ($adicionais | ForEach-Object { $_[0] })

    # Produtos.
    $produtos = Mapa (Chamar "GET" "/api/produtos" $null)
    function CriarProduto([string]$nome, $descricao, [decimal]$preco, [string]$categoria, $composicao, $adicionalIds) {
        if ($produtos.ContainsKey((Chave $nome))) { return }
        $null = Chamar "POST" "/api/produtos" @{
            nome = $nome; descricao = $descricao; preco = $preco; ativo = $true
            categoriaId = [int]$categorias[(Chave $categoria)]
            ingredienteIds = @($composicao | ForEach-Object { $_.ingredienteId }); ingredientes = $composicao; adicionalIds = $adicionalIds
        }
        $produtos[(Chave $nome)] = 0
        $criados.produtos++
    }

    foreach ($categoria in $lanches.Keys) {
        foreach ($l in $lanches[$categoria]) {
            # O código vem antes do nome: a lista fica em ordem de código e a cozinha reconhece pelo número.
            CriarProduto "$($l[0]) - $($l[1])" $l[2] $l[3] $categoria (Composicao $ingredientes $l[4]) $todosAdicionais
        }
    }
    foreach ($p in $porcoes) { CriarProduto $p[0] $p[1] $p[2] "Porções" @() @() }
    foreach ($b in $bebidas) { CriarProduto $b[0] $null $b[1] "Bebidas" @() @() }

    Write-Host ""
    Write-Host "Cardápio importado!" -ForegroundColor Green
    Write-Host ("  Categorias novas:   {0}" -f $criados.categorias)
    Write-Host ("  Ingredientes novos: {0}" -f $criados.ingredientes)
    if ($criados.valoresTroca -gt 0) { Write-Host ("  Valores de troca:   {0}" -f $criados.valoresTroca) }
    Write-Host ("  Adicionais novos:   {0}" -f $criados.adicionais)
    Write-Host ("  Produtos novos:     {0}" -f $criados.produtos)
    Write-Host "Confira na tela Cardápio do sistema."
} catch {
    Write-Host ""
    Write-Host "Não foi possível importar: $_" -ForegroundColor Red
    Write-Host "O sistema está aberto em $Url ? O nome e o PIN do gerente estão certos?"
} finally {
    Sair
}

if ($Host.Name -eq "ConsoleHost") { Read-Host "Aperte Enter para fechar" | Out-Null }
