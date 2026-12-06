# Diagnostico: por que o celular nao abre o Tiu Dri Lanches?
# Como usar: no PC do caixa, clique com o botao direito neste arquivo e escolha "Executar com o PowerShell".
# Ele so confere e mostra o resultado. No final pergunta se pode corrigir o que der para corrigir sozinho.

$servico = "TiuDriLanches"
$pasta = "C:\TiuDriLanches"
$exe = Join-Path $pasta "TiuDriLanches.exe"
$problemas = @()
$correcoes = @()

if (-not ([Security.Principal.WindowsPrincipal][Security.Principal.WindowsIdentity]::GetCurrent()).IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator)) {
    Start-Process powershell "-ExecutionPolicy Bypass -File `"$PSCommandPath`"" -Verb RunAs
    exit
}

function Ok([string]$t) { Write-Host "  [OK]  $t" -ForegroundColor Green }
function Ruim([string]$t) { Write-Host "  [X]   $t" -ForegroundColor Red }
function Info([string]$t) { Write-Host "        $t" -ForegroundColor Gray }

Write-Host ""
Write-Host "=== Tiu Dri Lanches - diagnostico de rede ===" -ForegroundColor Cyan
Write-Host ""

# 1. Versao instalada
Write-Host "1. Programa"
$config = Join-Path $pasta "appsettings.json"
if (-not (Test-Path $exe)) {
    Ruim "Nao encontrei $exe"
    $problemas += "Programa nao instalado em $pasta."
} elseif ((Get-Content $config -Raw -ErrorAction SilentlyContinue) -match '"Rede"') {
    Ok "Versao nova (com http://tiudri.local) instalada"
} else {
    Ruim "A versao instalada e a ANTIGA: ainda nao tem o endereco tiudri.local nem a porta 80"
    $problemas += "Versao antiga: gere a nova com publicar.bat, copie para $pasta e rode instalar-servico.ps1. Enquanto isso use http://IP:5000"
}

# 2. Servico
$s = Get-Service $servico -ErrorAction SilentlyContinue
if (-not $s) {
    Ruim "Servico $servico nao esta instalado"
    $problemas += "Rode scripts\instalar-servico.ps1."
} elseif ($s.Status -ne "Running") {
    Ruim "Servico parado ($($s.Status))"
    $problemas += "Servico parado."
    $correcoes += "servico"
} else {
    Ok "Servico rodando"
}

# 3. Portas
Write-Host ""
Write-Host "2. Portas"
$portas = @{}
foreach ($p in 80, 5000) {
    $c = Get-NetTCPConnection -State Listen -LocalPort $p -ErrorAction SilentlyContinue | Select-Object -First 1
    if (-not $c) { Ruim "Porta $p fechada (ninguem escutando)"; continue }
    $dono = (Get-Process -Id $c.OwningProcess -ErrorAction SilentlyContinue).ProcessName
    if ($c.OwningProcess -eq 4) { $dono = "System (IIS/HTTP.sys)" }
    if ($dono -like "TiuDri*") { Ok "Porta $p : Tiu Dri Lanches"; $portas[$p] = $true }
    else { Ruim "Porta $p ocupada por outro programa: $dono"; if ($p -eq 80) { $problemas += "A porta 80 esta com '$dono'. Use http://tiudri.local:5000 ou feche/desative esse programa." } }
}
$udp = Get-NetUDPEndpoint -LocalPort 5353 -ErrorAction SilentlyContinue |
    Where-Object { (Get-Process -Id $_.OwningProcess -ErrorAction SilentlyContinue).ProcessName -like "TiuDri*" }
$nomePc = $env:COMPUTERNAME
if ($udp) { Ok "Nome na rede (UDP 5353) ativo" }
elseif ($nomePc -ieq "tiudri") { Ok "O computador se chama TIUDRI: o proprio Windows responde por tiudri.local" }
else {
    Ruim "O Windows nao deixou o sistema responder por tiudri.local (porta UDP 5353 presa pelo Windows)"
    Info "Solucao: renomear este computador (hoje '$nomePc') para 'tiudri'; o proprio Windows passa a responder pelo nome."
    $problemas += "tiudri.local sem resposta: renomeie o computador para 'tiudri' (o script faz isso se voce aceitar) e reinicie. Enquanto isso, use o IP."
    $correcoes += "renomear"
}

# 4. Rede do Windows: Publica bloqueia (as regras do firewall valem para Privada)
Write-Host ""
Write-Host "3. Rede e firewall"
$perfis = Get-NetConnectionProfile -ErrorAction SilentlyContinue
foreach ($pf in $perfis) {
    if ($pf.NetworkCategory -eq "Public") {
        Ruim "A rede '$($pf.Name)' ($($pf.InterfaceAlias)) esta como PUBLICA: o Windows bloqueia os celulares"
        $problemas += "Rede '$($pf.Name)' como Publica."
        $correcoes += "privada"
    } else {
        Ok "Rede '$($pf.Name)' ($($pf.InterfaceAlias)) como $($pf.NetworkCategory)"
    }
}
$regras = Get-NetFirewallRule -DisplayName "Tiu Dri Lanches*" -ErrorAction SilentlyContinue
$tcp80 = $false
foreach ($r in $regras) {
    $pt = ($r | Get-NetFirewallPortFilter)
    Info "Regra '$($r.DisplayName)': $($pt.Protocol) $($pt.LocalPort -join ',') ativa=$($r.Enabled)"
    if ($pt.Protocol -eq "TCP" -and ($pt.LocalPort -contains "80")) { $tcp80 = $true }
}
if (-not $regras) { Ruim "Nenhuma regra do Tiu Dri no firewall"; $problemas += "Firewall sem liberacao."; $correcoes += "firewall" }
elseif (-not $tcp80) { Ruim "Firewall nao libera a porta 80 (regra antiga)"; $problemas += "Firewall com regra antiga."; $correcoes += "firewall" }
else { Ok "Firewall libera o sistema" }

# 5. Testes de acesso
Write-Host ""
Write-Host "4. Testes"
$ips = Get-NetIPAddress -AddressFamily IPv4 -ErrorAction SilentlyContinue |
    Where-Object { $_.IPAddress -notlike "127.*" -and $_.IPAddress -notlike "169.254.*" -and $_.InterfaceAlias -notlike "vEthernet*" } |
    Select-Object -ExpandProperty IPAddress
$enderecos = @()
foreach ($ip in $ips) {
    foreach ($p in 80, 5000) {
        $url = if ($p -eq 80) { "http://$ip" } else { "http://${ip}:$p" }
        try {
            $null = Invoke-WebRequest "$url/" -UseBasicParsing -TimeoutSec 4
            Ok "$url abre neste computador"
            $enderecos += $url
        } catch { Ruim "$url nao abre" }
    }
}

# Pergunta "quem e tiudri.local?" do jeito que o celular pergunta.
try {
    $nome = "tiudri"
    $q = [byte[]](@(0x12, 0x34, 0, 0, 0, 1, 0, 0, 0, 0, 0, 0, $nome.Length) + [Text.Encoding]::ASCII.GetBytes($nome) +
        @(5) + [Text.Encoding]::ASCII.GetBytes("local") + @(0, 0, 1, 0, 1))
    $u = New-Object Net.Sockets.UdpClient
    $u.Client.ReceiveTimeout = 2000
    $alvo = if ($ips) { $ips[0] } else { "127.0.0.1" }
    $null = $u.Send($q, $q.Length, $alvo, 5353)
    $de = New-Object Net.IPEndPoint([Net.IPAddress]::Any, 0)
    $resp = $u.Receive([ref]$de)
    $ipResp = ($resp[($resp.Length - 4)..($resp.Length - 1)] -join ".")
    Ok "tiudri.local responde com o IP $ipResp"
    $u.Close()
} catch {
    Ruim "tiudri.local nao respondeu"
}

# Resultado
Write-Host ""
Write-Host "=== Resultado ===" -ForegroundColor Cyan
if ($enderecos.Count) {
    Write-Host "No celular (mesmo Wi-Fi do computador), teste nesta ordem:" -ForegroundColor Yellow
    if ($udp -or $nomePc -ieq "tiudri") {
        if ($portas[80]) { Write-Host "    http://tiudri.local" -ForegroundColor Yellow } else { Write-Host "    http://tiudri.local:5000" -ForegroundColor Yellow }
    }
    foreach ($e in $enderecos) { Write-Host "    $e" -ForegroundColor Yellow }
}
if ($problemas.Count) {
    Write-Host ""
    Write-Host "Problemas encontrados:" -ForegroundColor Red
    foreach ($p in $problemas) { Write-Host "  - $p" }
} else {
    Write-Host ""
    Write-Host "Neste computador esta tudo certo. Se o celular ainda nao abrir:" -ForegroundColor Green
    Write-Host "  - Confira se o celular esta no MESMO Wi-Fi (nao em rede de visitantes nem nos dados moveis)."
    Write-Host "  - Digite com http:// na frente. No Android, se tiudri.local nao abrir, use o endereco com o IP."
    Write-Host "  - Rede de visitantes ('guest') do roteador costuma isolar os aparelhos: use a rede principal."
}

$correcoes = $correcoes | Select-Object -Unique
if ($correcoes.Count) {
    Write-Host ""
    $r = Read-Host "Posso corrigir agora ($($correcoes -join ', '))? [S/N]"
    if ($r -match '^[sS]') {
        if ($correcoes -contains "privada") {
            $perfis | Where-Object { $_.NetworkCategory -eq "Public" } | ForEach-Object { Set-NetConnectionProfile -InterfaceIndex $_.InterfaceIndex -NetworkCategory Private }
            Write-Host "Rede marcada como Privada." -ForegroundColor Green
        }
        if ($correcoes -contains "firewall") {
            Get-NetFirewallRule -DisplayName "Tiu Dri Lanches*" -ErrorAction SilentlyContinue | Remove-NetFirewallRule
            New-NetFirewallRule -DisplayName "Tiu Dri Lanches" -Direction Inbound -Protocol TCP -LocalPort 80,5000 -Action Allow -Profile Private,Domain | Out-Null
            New-NetFirewallRule -DisplayName "Tiu Dri Lanches (nome na rede)" -Direction Inbound -Protocol UDP -LocalPort 5353 -Program $exe -Action Allow -Profile Private,Domain | Out-Null
            Write-Host "Firewall liberado (TCP 80 e 5000, UDP 5353)." -ForegroundColor Green
        }
        if ($correcoes -contains "servico") { Start-Service $servico; Write-Host "Servico iniciado." -ForegroundColor Green }
        if ($correcoes -contains "renomear") {
            Write-Host ""
            Write-Host "Atencao: impressoras ou pastas compartilhadas por OUTROS computadores pelo nome '$nomePc' precisam ser ajustadas depois." -ForegroundColor DarkYellow
            Write-Host "(As impressoras do Tiu Dri ligadas neste computador por USB nao sao afetadas.)" -ForegroundColor DarkYellow
            if ((Read-Host "Renomear '$nomePc' para 'tiudri'? [S/N]") -match '^[sS]') {
                Rename-Computer -NewName "tiudri" -Force
                Write-Host "Computador renomeado. REINICIE o computador para valer." -ForegroundColor Green
                if ((Read-Host "Reiniciar agora? [S/N]") -match '^[sS]') { Restart-Computer -Force }
            }
        }
        Write-Host "Pronto. Teste de novo no celular."
    }
}
Write-Host ""
Read-Host "Enter para sair"
