# Remove o servico do Windows (os dados em C:\TiuDriLanches\dados NAO sao apagados).
if (-not ([Security.Principal.WindowsPrincipal][Security.Principal.WindowsIdentity]::GetCurrent()).IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator)) {
    Start-Process powershell "-ExecutionPolicy Bypass -File `"$PSCommandPath`"" -Verb RunAs
    exit
}
Stop-Service TiuDriLanches -ErrorAction SilentlyContinue
sc.exe delete TiuDriLanches
Get-NetFirewallRule -DisplayName "Tiu Dri Lanches*" -ErrorAction SilentlyContinue | Remove-NetFirewallRule
Write-Host "Servico removido."
Read-Host "Enter para sair"
