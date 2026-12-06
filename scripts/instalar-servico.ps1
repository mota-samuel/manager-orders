# Instala o Tiu Dri Lanches como servico do Windows: inicia sozinho quando o computador liga.
# Como usar: copie a pasta "publicado" para C:\TiuDriLanches, clique com o botao direito
# neste arquivo e escolha "Executar com o PowerShell" (como Administrador).

$ErrorActionPreference = "Stop"
$pasta = "C:\TiuDriLanches"
$exe = Join-Path $pasta "TiuDriLanches.exe"
$servico = "TiuDriLanches"
$porta = 5000          # sempre aberta (cartoes de QR antigos)
$portaPrincipal = 80   # endereco sem numero: http://tiudri.local
$nomeNaRede = "tiudri.local"

if (-not ([Security.Principal.WindowsPrincipal][Security.Principal.WindowsIdentity]::GetCurrent()).IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator)) {
    Start-Process powershell "-ExecutionPolicy Bypass -File `"$PSCommandPath`"" -Verb RunAs
    exit
}

if (-not (Test-Path $exe)) {
    Write-Host "Nao encontrei $exe. Copie a pasta 'publicado' para $pasta primeiro." -ForegroundColor Red
    Read-Host "Enter para sair"; exit 1
}

if (Get-Service $servico -ErrorAction SilentlyContinue) {
    Write-Host "Servico ja existe, reiniciando..."
    Stop-Service $servico -ErrorAction SilentlyContinue
    sc.exe delete $servico | Out-Null
    Start-Sleep 2
}

New-Service -Name $servico -BinaryPathName "`"$exe`"" -DisplayName "Tiu Dri Lanches" `
    -Description "Sistema de pedidos do Tiu Dri Lanches" -StartupType Automatic | Out-Null
# Reinicia sozinho se cair.
sc.exe failure $servico reset= 86400 actions= restart/5000/restart/5000/restart/5000 | Out-Null

# Firewall: telas (TCP 80 e 5000) e o nome na rede (mDNS, UDP 5353). Recria para pegar portas novas.
Get-NetFirewallRule -DisplayName "Tiu Dri Lanches*" -ErrorAction SilentlyContinue | Remove-NetFirewallRule
New-NetFirewallRule -DisplayName "Tiu Dri Lanches" -Direction Inbound -Protocol TCP -LocalPort $portaPrincipal,$porta `
    -Action Allow -Profile Private,Domain | Out-Null
New-NetFirewallRule -DisplayName "Tiu Dri Lanches (nome na rede)" -Direction Inbound -Protocol UDP -LocalPort 5353 `
    -Program $exe -Action Allow -Profile Private,Domain | Out-Null

Start-Service $servico
Start-Sleep 3

# A porta 80 pode estar ocupada por outro programa (IIS, Skype antigo...): ai o sistema fica so na 5000.
$em80 = $false
try { $em80 = (Invoke-WebRequest "http://localhost:$portaPrincipal/" -UseBasicParsing -TimeoutSec 5).StatusCode -eq 200 } catch { }
$sufixo = if ($em80) { "" } else { ":$porta" }

$ips = Get-NetIPAddress -AddressFamily IPv4 | Where-Object { $_.IPAddress -notlike "127.*" -and $_.IPAddress -notlike "169.254.*" } |
    Select-Object -ExpandProperty IPAddress
Write-Host ""
Write-Host "Instalado e rodando!" -ForegroundColor Green
Write-Host "Neste computador: http://localhost$sufixo"
Write-Host ""
Write-Host "Nos celulares/tablets (mesmo Wi-Fi), digite:" -ForegroundColor Cyan
Write-Host "    http://$nomeNaRede$sufixo" -ForegroundColor Yellow
foreach ($ip in $ips) { Write-Host "    se nao abrir (alguns Android): http://${ip}$sufixo" -ForegroundColor Cyan }
if (-not $em80) { Write-Host "Aviso: a porta $portaPrincipal esta ocupada por outro programa; use o endereco com :$porta." -ForegroundColor DarkYellow }
Write-Host ""
Write-Host "Dica: a rede do Windows deve estar como 'Privada' para os celulares conseguirem acessar."
Read-Host "Enter para sair"
