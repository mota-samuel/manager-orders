@echo off
REM Gera a versao pronta para rodar no computador da lanchonete (nao precisa instalar o .NET).
REM Resultado: pasta "publicado" na raiz do projeto.
cd /d "%~dp0.."
dotnet publish src\TiuDri.Web -c Release -r win-x64 --self-contained -o publicado
if errorlevel 1 (
  echo.
  echo ERRO ao gerar. Verifique se o .NET 8 SDK esta instalado: https://dotnet.microsoft.com/download/dotnet/8.0
  pause
  exit /b 1
)
echo.
echo Pronto! Copie a pasta "publicado" para C:\TiuDriLanches no computador do caixa.
pause
