# Tiu Dri Lanches: sistema de pedidos

Sistema web para anotar pedidos no balcão e nas mesas, imprimir os pedidos para a cozinha
na impressora de cupom (Epson TM-T20X), editar ou cancelar pedidos e fechar a conta.

- **Back-end:** C# / ASP.NET Core 8 + Entity Framework Core + SQLite
- **Front-end:** HTML, CSS e JavaScript puro (sem framework), feito para celular, tablet e computador
- **Impressão:** comandos ESC/POS enviados direto para a impressora (USB pelo Windows, ou rede)

## Como funciona

```
 Celulares / tablets  ──Wi-Fi──►  PC do caixa (Windows)  ──USB──►  Epson TM-T20X
   (navegador)                    TiuDriLanches.exe
                                  + banco SQLite (dados/)
```

O sistema roda num computador da lanchonete. Os aparelhos acessam pelo navegador, no endereço
do computador (ex.: `http://192.168.0.10:5000`). Não precisa de internet.

## Funcionalidades

| Tela | O que faz |
|---|---|
| **Pedidos** | Mesas (livre/ocupada com o total) e pedidos de balcão abertos. Atualiza sozinha quando outro aparelho lança algo. |
| **Comanda** | Adicionar itens (tirar ingredientes, incluir adicionais pagos, observação), **enviar para a cozinha** (imprime só os itens novos), editar, cancelar, pré-conta, reimprimir. |
| **Fechar conta** | Desconto, taxa de serviço opcional, **pagamento misto** (dinheiro + Pix + cartão) e **cálculo de troco**. Imprime o comprovante. |
| **Histórico** | Contas fechadas/canceladas por dia, total vendido e total por forma de pagamento. 2ª via do comprovante. |
| **Cardápio** | Categorias, produtos, preços, ingredientes (retiráveis) e adicionais (pagos). |
| **Config.** | Nome no cupom, quantidade de mesas, taxa de serviço, impressoras, **qual impressora imprime cada documento** e aparelhos/pessoas. |

### Regras importantes
- **Várias comandas por mesa:** ex.: "Mesa 5 - João" e "Mesa 5 - Maria".
- **Pedido aos poucos:** cada "Enviar para cozinha" imprime só o que ainda não foi enviado.
- **Item já na cozinha:** editar imprime um aviso de **ALTERAÇÃO** (antes/agora), e cancelar imprime **CANCELADO**.
- **Item não enviado:** pode ser editado/removido sem imprimir nada.
- Não dá para fechar a conta com itens não enviados para a cozinha.
- Pix e cartão não geram troco; só o dinheiro.
- Preço do item é guardado no pedido: mudar o cardápio não altera pedidos antigos.
- Todos os registros guardam **quem** fez (nome do aparelho) e **quando**.

### "Login" por aparelho
No primeiro acesso, a pessoa informa o nome. O aparelho recebe um código guardado no navegador
(cookie) e passa a ser reconhecido nos próximos acessos. O IP do primeiro acesso é registrado
para consulta. Em **Config. → Aparelhos e pessoas** dá para renomear, bloquear ou remover aparelhos.

> Por que não usar só o IP? O roteador muda o IP dos aparelhos de tempos em tempos; o sistema
> "esqueceria" quem é a pessoa. O código no navegador não muda.

### Documentos impressos e para onde vão
Cada tipo de documento pode sair numa impressora diferente (e com N cópias):

| Documento | Quando sai |
|---|---|
| Pedido para cozinha | Ao tocar em "Enviar para cozinha" e em "Reimprimir pedido" |
| Alteração / cancelamento | Ao editar ou cancelar item já enviado, ou cancelar a comanda |
| Pré-conta (conferência) | Botão "Pré-conta", para o cliente conferir antes de pagar |
| Comprovante de fechamento | Ao fechar a conta (com pagamentos e troco) |

Todos os cupons trazem "NÃO É DOCUMENTO FISCAL".

---

## Instalação no computador da lanchonete (Windows 10/11)

### 1. Gerar o programa
Em qualquer computador com o [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0) instalado:

```bat
git clone <url-deste-repositorio>
cd TiuDriLanches
scripts\publicar.bat
```

Isso cria a pasta `publicado`, que já inclui tudo. O PC da lanchonete **não precisa** ter o .NET instalado.

### 2. Copiar e instalar
1. Copie a pasta `publicado` para `C:\TiuDriLanches` no PC do caixa.
2. Clique com o botão direito em `scripts\instalar-servico.ps1` → **Executar com o PowerShell**.
   - Ele instala o sistema como serviço do Windows (liga sozinho junto com o computador),
     libera a porta 5000 no firewall e mostra o endereço para os celulares.
3. Para só testar sem instalar: dê dois cliques em `C:\TiuDriLanches\TiuDriLanches.exe`
   e acesse `http://localhost:5000`.

> **Dica:** configure no roteador um **IP fixo** para o PC do caixa, assim o endereço dos celulares
> nunca muda. A rede do Windows precisa estar como **Privada**.

### 3. Configurar a Epson TM-T20X (USB)
1. Instale o driver da Epson (*TM-T20X Advanced Printer Driver*, no site da Epson) e ligue a impressora no USB.
   Ela deve aparecer em *Configurações do Windows → Impressoras*.
2. No sistema: **Config. → Impressoras → + Adicionar**
   - Tipo: **USB (instalada no Windows)**
   - Escolha a impressora na lista
   - Caracteres por linha: **48** (papel de 80 mm)
3. Toque em **Testar**. A régua de números deve caber em uma linha e os acentos devem sair certos.
   - Acentos errados? Edite a impressora e marque **"Imprimir sem acentos"**.
4. Em **Onde imprimir cada documento**, troque "Teste (arquivo)" pela Epson em todos os tipos e salve.

> Enquanto nenhuma impressora real estiver configurada, os cupons são gravados como texto em
> `C:\TiuDriLanches\impressoes\` (impressora "Teste (arquivo)"), útil para conferir o layout.

Se a impressora for trocada por uma **de rede**, use o tipo "Rede (IP)" com `IP:9100`.

### Backup
Todos os dados ficam em `C:\TiuDriLanches\dados\`. Para fazer backup, pare o serviço
(ou feche o programa) e copie a pasta `dados` inteira.

### Atualizar para uma nova versão
1. Gere de novo com `scripts\publicar.bat`.
2. No PC do caixa: pare o serviço (`services.msc` → Tiu Dri Lanches → Parar),
   copie os arquivos novos por cima de `C:\TiuDriLanches` (**sem apagar a pasta `dados`**) e inicie o serviço.
   O banco é atualizado automaticamente.

---

## Desenvolvimento

```bash
dotnet run --project src/TiuDri.Web        # http://localhost:5000
dotnet test                                # testes
```

Alterou o modelo de dados? Crie uma migração:
```bash
dotnet tool install --global dotnet-ef --version 8.0.11
dotnet ef migrations add NomeDaMudanca --project src/TiuDri.Web -o Data/Migrations
```

### Estrutura
```
src/TiuDri.Web/
  Program.cs                 inicialização
  Domain/                    entidades (Comanda, Item, Produto...) e regras de fechamento/troco
  Data/                      DbContext e migrações (SQLite)
  Endpoints/                 API REST (/api/...)
  Impressao/                 layout dos cupons, ESC/POS, impressão USB (Windows), rede e arquivo
  Infra/                     identificação de aparelhos e avisos em tempo real (SSE)
  wwwroot/                   telas (HTML/CSS/JS)
tests/TiuDri.Tests/          testes de pagamento/troco e de impressão
scripts/                     publicar e instalar no Windows
```

## Próximos passos (fora da 1ª versão)
- Níveis de permissão (quem pode cancelar, mexer em preços, ver relatórios)
- Relatórios e fechamento de caixa
- Emissão fiscal (NFC-e)
