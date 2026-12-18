<#
  Libera um adicional (ex.: Cebola) em todos os lanches de uma vez.

  Como usar (com o sistema rodando):
    powershell -ExecutionPolicy Bypass -File .\habilitar-adicional.ps1 -Adicional "Cebola"
  Pede o nome e o PIN de um gerente (ou passe -Gerente "Nome" -Pin 1234).

  Quais produtos entram: os que têm ingredientes no cadastro (lanches e cachorros-quentes).
  Porções e bebidas ficam de fora. Para escolher pelas categorias:
    ... -Adicional "Cebola" -Categorias "Lanches de Hambúrguer","Cachorro-Quente"

  Mostra a lista e pede confirmação antes de mudar. Pode rodar de novo: quem já tem o adicional é pulado.
  Para tirar depois de um produto específico, use a tela Cardápio.
#>
param(
    [Parameter(Mandatory = $true)][string]$Adicional,
    [string[]]$Categorias = @(),
    [string]$Url = "http://localhost:5000",
    [string]$Gerente,
    [string]$Pin,
    [switch]$SemConfirmar
)

$ErrorActionPreference = "Stop"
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

# Invoke-RestMethod pode devolver a lista JSON como um objeto só: abre item a item.
function Lista([string]$caminho) { return @(Chamar "GET" $caminho $null | ForEach-Object { $_ }) }

function Igual([string]$a, [string]$b) { return $a.Trim().ToLowerInvariant() -eq $b.Trim().ToLowerInvariant() }

try {
    Write-Host "Conectando em $Url ..."
    EntrarComoGerente

    $adic = (Lista "/api/adicionais") | Where-Object { Igual $_.nome $Adicional } | Select-Object -First 1
    if (-not $adic) { throw "Não encontrei o adicional '$Adicional'. Confira o nome em Cardápio → Adicionais." }

    $cats = Lista "/api/categorias"
    $bebidas = @($cats | Where-Object { $_.bebida } | ForEach-Object { $_.id })
    if ($Categorias.Count -gt 0) {
        $escolhidas = @()
        foreach ($c in $Categorias) {
            $cat = $cats | Where-Object { Igual $_.nome $c } | Select-Object -First 1
            if (-not $cat) { throw "Não encontrei a categoria '$c'." }
            $escolhidas += $cat.id
        }
    }

    $produtos = (Lista "/api/produtos") | Where-Object {
        if ($Categorias.Count -gt 0) { $escolhidas -contains $_.categoriaId }
        else { ($bebidas -notcontains $_.categoriaId) -and @($_.ingredientes).Count -gt 0 }
    }
    $faltando = @($produtos | Where-Object { @($_.adicionalIds) -notcontains $adic.id })

    if ($faltando.Count -eq 0) {
        Write-Host "Todos os lanches já têm '$($adic.nome)'. Nada a fazer." -ForegroundColor Green
    } else {
        Write-Host ""
        Write-Host "'$($adic.nome)' (R$ $($adic.preco)) será liberado em $($faltando.Count) produto(s):"
        $faltando | ForEach-Object { Write-Host ("  - {0}  ({1})" -f $_.nome, $_.categoria) }
        $ok = $SemConfirmar -or ((Read-Host "Confirmar? (S/N)") -match '^[sS]')
        if (-not $ok) { Write-Host "Cancelado. Nada foi alterado." }
        else {
            foreach ($p in $faltando) {
                $null = Chamar "PUT" "/api/produtos/$($p.id)" @{
                    nome = $p.nome; descricao = $p.descricao; preco = $p.preco; categoriaId = $p.categoriaId; ativo = $p.ativo
                    ingredienteIds = @($p.ingredienteIds)
                    ingredientes = @($p.ingredientes | ForEach-Object { @{ ingredienteId = $_.ingredienteId; quantidade = $_.quantidade } })
                    adicionalIds = @(@($p.adicionalIds) + $adic.id)
                }
            }
            Write-Host ""
            Write-Host "Pronto! '$($adic.nome)' liberado em $($faltando.Count) produto(s)." -ForegroundColor Green
        }
    }
} catch {
    Write-Host ""
    Write-Host "Não foi possível concluir: $_" -ForegroundColor Red
    Write-Host "O sistema está aberto em $Url ? O nome e o PIN do gerente estão certos?"
} finally {
    Sair
}

if ($Host.Name -eq "ConsoleHost" -and -not $SemConfirmar) { Read-Host "Aperte Enter para fechar" | Out-Null }
