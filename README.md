# Tiu Dri Lanches: sistema de pedidos

Sistema web para anotar pedidos no balcão e nas mesas, imprimir os pedidos para a cozinha
na impressora de cupom (Epson TM-T20X), editar ou cancelar pedidos e fechar a conta.

- **Back-end:** C# / ASP.NET Core 8 + Entity Framework Core + SQLite, em camadas (Clean Architecture, DDD e SOLID)
- **Front-end:** HTML, CSS e JavaScript puro (sem framework), feito para celular, tablet e computador
- **Impressão:** comandos ESC/POS enviados direto para a impressora (USB pelo Windows, ou rede)

## Como funciona

```
 Celulares / tablets  ──Wi-Fi──►  PC do caixa (Windows)  ──USB──►  Epson TM-T20X
   (navegador)                    TiuDriLanches.exe
                                  + banco SQLite (dados/)
```

O sistema roda num computador da lanchonete. Os aparelhos acessam pelo navegador, digitando
**`http://tiudri.local`** (ou o IP do computador, ex.: `http://192.168.0.10`). Não precisa de internet.

## Funcionalidades

| Tela | O que faz |
|---|---|
| **Pedidos** | Mesas (livre/ocupada com o total) e pedidos de balcão abertos. Atualiza sozinha quando outro aparelho lança algo. |
| **Comanda** | Adicionar itens (tirar ingredientes, incluir adicionais pagos, observação), **enviar para a cozinha** (imprime só os itens novos), editar, cancelar, pré-conta, reimprimir. |
| **Fechar conta** | Desconto, taxa de serviço opcional, **pagamento misto** (dinheiro + Pix + cartão) e **cálculo de troco**. Imprime o comprovante. |
| **Comer aqui / levar / retirada** | Escolhido ao abrir o pedido de balcão (mesa abre como "comer aqui") e alterável em "Mesa / cliente / levar". Cada item pode ser diferente (ex.: na mesa, um lanche para levar), inclusive no pedido pelo celular do cliente. O cupom da cozinha mostra **PARA LEVAR** / **RETIRADA** em destaque e marca o item diferente com `>> PARA LEVAR`. Mudar depois que já foi para a cozinha imprime um aviso de ALTERAÇÃO. A taxa de serviço só é calculada sobre os itens para comer aqui. |
| **Pedido pronto e tempo médio** | Quando o lanche sai no passa-prato, toque **✓ Pronto** na fila "Na cozinha" do painel (ou na comanda), inclusive em conta já fechada (balcão que pagou antes). Com **20+ pedidos prontos nos últimos 60 dias**, a previsão é estatística: regressão linear `tempo = preparo fixo + X × lanches do pedido + Y × lanches já na fila` (a fila de cada pedido no momento em que entrou), com os pedidos recentes pesando mais (meia-vida de 14 dias), e o **"até"** pelo percentil 80 dos erros (8 de cada 10 saem antes). A fila mostra "falta ~X min" ou "X min além do previsto". Antes disso vale a média simples: tempo dos pedidos ÷ lanches (últimas 2 h ou do dia), previsão = (fila + lanches do pedido) × tempo por lanche, nunca menos que o tempo típico de um pedido de 1 lanche. Bebidas não contam; "pronto" com menos de 1 min (engano) ou mais de 2 h (esqueceram) fica fora, e o que não for marcado em 2 h sai da fila. |
| **Diversos (preço livre)** | Em Cardápio, cadastre um produto (ex.: "Diversos") e marque **Preço livre**. Ao lançar, a tela pede o **valor** de uma unidade e a **descrição/observação** (ex.: "paçoca e bala"). Dá para editar o valor depois. Não aparece no pedido pelo celular do cliente. Vai para a cozinha como qualquer item; numa categoria de bebidas, segue as regras de bebida. |
| **Nome do cliente depois** | Na tela da comanda, logo abaixo do título: "＋ Nome do cliente" (ou "👤 João ✏️" para trocar). Um toque, digita e salva; não imprime nada e não mexe na mesa nem em levar/retirada. |
| **Trocar de mesa** | Botão "Mesa / cliente / levar" na comanda. Leva a conta inteira (itens e pagamentos parciais). Se a mesa nova já estiver ocupada, as contas continuam separadas (a mesa fica com mais de uma comanda). Sai aviso de **MUDOU DE MESA** no balcão e, se houver itens em preparo, na cozinha. |
| **Cada um paga o seu** | Na tela de fechar, modo **Por itens**: marque o que uma pessoa consumiu e receba só isso (com taxa/desconto próprios). Sai um **comprovante parcial**, os itens ficam "✓ Pago" e a comanda continua aberta com o que **falta pagar**. Linha com mais de uma unidade (ex.: 2x X-Bacon): ao marcar, escolha quantas esta pessoa paga ("Pagar 1 de 2"); a unidade paga vira uma linha própria e o resto continua em aberto. Quando o último item é pago, a conta fecha sozinha. |
| **Dividir por pessoas** | Botões − / + mostram quanto cada um paga, sem perder centavo (R$ 100,00 / 3 = 2 × 33,33 + 1 × 33,34). Tocar no valor joga ele no campo de pagamento; dá para imprimir a **conferência dividida**. |
| **Pedido pelo celular (QR Code)** | Cada mesa tem um cartão com 2 QR Codes: **① conecta no Wi-Fi** e **② abre o cardápio da mesa**. O cliente monta o pedido (tira ingrediente, põe adicional, bebida agora ou junto), vê a conta da mesa e pode **chamar o garçom** ou **pedir a conta**. Tudo aparece no painel com **aviso sonoro**; o atendente confere e envia para a cozinha. |
| **Agilidade no celular (garçom)** | Tocar numa **mesa livre** já abre a comanda com o cardápio (se sair sem lançar nada, a comanda vazia é apagada). Produto sem opções (bebidas, porções) entra com **1 toque** e aviso **Desfazer**; ⚙ abre quantidade/observação. Ingredientes em botões (toque para tirar), adicionais recolhidos. **"+ Item" e "Enviar"** ficam fixos no rodapé. O teclado só abre quando você toca num campo. Chamados vibram o celular. |
| **Agilidade no balcão (PC)** | Ao fechar a conta o cursor já está no valor: **D** = Dinheiro, **P** = Pix, **C** = Cartão, **Enter** confirma. Botões de dinheiro em 1 clique (**valor exato**, R$ 20, 50, 100…) mostram o troco na hora. O painel mostra **🕒 há quanto tempo** foi o último envio para a cozinha de cada mesa. |
| **Ingrediente em dobro (ex.: Duplo)** | No produto, cada ingrediente tem quantidade (**2× Hambúrguer**). No ingrediente, o **desconto ao tirar** (R$ por unidade; vazio = não muda o preço). Na comanda e no QR, cada toque no botão tira mais 1: "tira 1 de 2" → "sem Hambúrguer" → volta. O preço cai sozinho (ex.: Duplo R$ 32 − 1 hambúrguer de R$ 8 = R$ 24) e a cozinha recebe **"SEM: 1 de 2 Hambúrguer"**. Tirar algo que tem desconto e pôr um adicional não precisa da avaliação de troca: o preço já fica certo. |
| **Adicional em dobro (2 ovos, 2 salsichas)** | Cada adicional tem − / + (até 10). Cobra por unidade (2 × Ovo R$ 3,50 = R$ 7,00) e a cozinha recebe **"COM: +2x Ovo"**. Vale para o garçom e para o pedido pelo QR Code. Pedidos antigos continuam com 1 unidade. |
| **Histórico** | Contas fechadas/canceladas por dia, total vendido e total por forma de pagamento. 2ª via do comprovante. |
| **Cardápio** | Categorias, produtos, preços, ingredientes (retiráveis) e adicionais (pagos). |
| **Config.** | Nome no cupom, quantidade de mesas, taxa de serviço, **endereço do sistema na rede** (tiudri.local e IP), impressoras, **qual impressora imprime cada documento** pessoas e aparelhos. |

### Regras importantes
- **Várias comandas por mesa:** ex.: "Mesa 5 - João" e "Mesa 5 - Maria".
- **Pedido aos poucos:** cada "Enviar para cozinha" imprime só o que ainda não foi enviado.
- **Item já na cozinha:** editar imprime um aviso de **ALTERAÇÃO** (antes/agora), e cancelar imprime **CANCELADO**.
- **Item não enviado:** pode ser editado/removido sem imprimir nada.
- Não dá para fechar a conta com itens não enviados para a cozinha (mas dá para receber, por itens, os que já foram).
- Item já pago não pode ser editado nem cancelado, e comanda com pagamento parcial não pode ser cancelada.
- **Bebidas agora ou junto com o lanche:** ao lançar uma bebida (categoria marcada como "de bebidas"),
  o atendente escolhe **Agora** ou **Junto com o lanche**. No envio, as de "agora" saem num cupom próprio
  ("BEBIDAS - ENTREGAR AGORA", com mesa e cliente); as outras saem no fim do cupom da cozinha, na seção
  "BEBIDAS - JUNTO COM O LANCHE".
- **Troca de ingrediente:** se o atendente tira um ingrediente e coloca um adicional (ex.: tira bacon, põe ovo),
  abre uma janela comparando o valor do que saiu com o que entrou. O atendente escolhe: cobrar os adicionais,
  cobrar/descontar só a diferença, manter o preço do lanche ou outro valor. O valor de troca de cada ingrediente
  é cadastrado em **Cardápio → Ingredientes**. O ajuste aparece na pré-conta e no comprovante; a cozinha não é
  avisada quando só o preço muda.
- **Pediu e já pagou no balcão**: lance os itens e vá direto em **Fechar conta**, sem enviar antes. Ao
  confirmar o pagamento, o pedido vai para a cozinha com **PAGO** em destaque no cupom.
- Pix e cartão não geram troco; só o dinheiro.
- Preço do item é guardado no pedido: mudar o cardápio não altera pedidos antigos.
- Todos os registros guardam **quem** fez (nome do aparelho) e **quando**.

### Entrada: pessoas, PIN e aprovação do caixa
1. **Primeira vez**: no computador do caixa, toque em **👤 → Entrar como gerente** e cadastre o
   **primeiro gerente** (nome + PIN de 4 números). Entrando com ele, cadastre a equipe em
   **Config. → Pessoas** (nome, telefone e nível). Caixa e gerente recebem um **PIN de 4 números**.
2. No celular, a pessoa abre o sistema e **toca no próprio nome**:
   - **Equipe**: o celular fica em *Aguardando aprovação* e aparece um aviso no topo da tela de quem
     entrou como caixa ou gerente (no computador ou no celular): *"🔔 Léo quer entrar — Android · 19:05 —
     Recusar / Aprovar"*. Aprovado, o celular entra sozinho. Sem resposta, o pedido expira em 10 minutos.
   - **Caixa e gerente**: digitam o PIN e entram na hora, sem depender de ninguém (🔒 ao lado do nome).
     Esqueceu o PIN? Dá para pedir aprovação também. **5 PINs errados bloqueiam o nome por 5 minutos**;
     trocar o PIN no caixa desbloqueia.
3. O **computador do caixa** (`localhost`) **abre sem login, como "Caixa"**: pedidos, receber e fechar
   conta, aprovar a equipe. Para cardápio, histórico e configurações: **👤 → Entrar como gerente**,
   escolher o nome e digitar o PIN. Ao terminar, **👤 → Sair (voltar ao Caixa)**.

O aparelho fica lembrado pelo navegador (cookie), então só se escolhe o nome de novo ao trocar de
celular, limpar os dados do navegador ou mudar o endereço do sistema. Tocando no 👤 do topo:
**Sair / trocar de usuário**.

Quem aprova o quê: **equipe**, quem entrou como caixa ou gerente; **caixa**, um gerente; **gerente**,
só um gerente logado no computador do caixa. Gerente no celular cadastra e altera pessoas da
**equipe**; caixa e gerente só se cadastram ou alteram por um gerente no computador do caixa.

Em **Config. → Pessoas → Editar**: mudar nível ou PIN, **desativar** (bloqueia todos os aparelhos
dela), **desconectar aparelhos** (celular perdido: ela entra de novo escolhendo o nome) ou remover.
Em **Config. → Aparelhos** aparece o último acesso de cada aparelho e quem aprovou. Aparelhos de
antes do cadastro de pessoas continuam funcionando; em *Editar*, ligue cada um à pessoa certa.

> Deixe o **IP do PC fixo** (reserva de DHCP no roteador): o cookie é guardado por endereço,
> então se o IP mudar todos os celulares precisam escolher o nome de novo.

> Por que não usar o IP ou o MAC? O roteador muda o IP dos aparelhos de tempos em tempos, e o
> navegador não envia o MAC ao servidor (os celulares ainda usam um MAC aleatório por rede).
> O número do celular também não chega ao servidor: por isso a pessoa escolhe o nome.

### Níveis de acesso
| Quem | O que acessa |
|------|--------------|
| **Equipe** | Só a tela de **Pedidos**: abrir comanda, lançar/alterar itens, enviar para a cozinha, reimprimir pedido, pré-conta, cancelar, atender chamado |
| **Caixa** | Pedidos + **receber e fechar conta** (conta inteira ou por itens), reimprimir comprovante e **histórico** |
| **Gerente** | Tudo: o do caixa + cardápio, configurações, impressoras, QR Codes, pessoas e aparelhos |
| **Computador do caixa** (`localhost`) | Caixa, sem login; gerente só com nome de gerente + PIN |

O nível é da pessoa (**Config. → Pessoas**) e vale para todos os aparelhos dela. As regras valem
também na API (resposta 403), não apenas escondendo botões.

### Documentos impressos e para onde vão
Cada tipo de documento pode sair numa impressora diferente (e com N cópias):

| Documento | Quando sai |
|---|---|
| Pedido para cozinha | Ao tocar em "Enviar para cozinha" e em "Reimprimir pedido" |
| Alteração / cancelamento / troca de mesa (cozinha) | Ao editar ou cancelar item já enviado, cancelar a comanda, ou trocar de mesa com itens em preparo ("MUDOU DE MESA", com os itens e onde entregar) |
| Pré-conta (conferência) | Botão "Pré-conta", para o cliente conferir antes de pagar |
| Comprovante de fechamento | Ao fechar a conta (com pagamentos e troco) |
| Bebidas para entregar agora | No envio, se houver bebida marcada como "Agora" (pode sair numa impressora do bar/balcão) |
| Troca de mesa (aviso no balcão) | Ao trocar a comanda de mesa (ou mesa ⇄ balcão): "MUDOU DE MESA", de onde para onde e os itens. Começa na impressora da pré-conta. Se for a mesma impressora da cozinha, sai um cupom só |

Todos os cupons trazem "NÃO É DOCUMENTO FISCAL".

---

## Instalação no computador da lanchonete (Windows 10/11)

### 1. Gerar o programa
Em qualquer computador com o [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0) instalado:

```bat
git clone https://github.com/mota-samuel/manager-orders
cd manager-orders
scripts\publicar.bat
```

Isso cria a pasta `publicado`, que já inclui tudo. O PC da lanchonete **não precisa** ter o .NET instalado.

### 2. Copiar e instalar
1. Copie a pasta `publicado` para `C:\TiuDriLanches` no PC do caixa.
2. Clique com o botão direito em `scripts\instalar-servico.ps1` → **Executar com o PowerShell**.
   - Ele instala o sistema como serviço do Windows (liga sozinho junto com o computador),
     libera no firewall as portas 80 e 5000 (telas) e 5353 (nome na rede) e mostra o endereço para os celulares.
3. Para só testar sem instalar: dê dois cliques em `C:\TiuDriLanches\TiuDriLanches.exe`
   e acesse `http://localhost`.

> **Dica:** a rede do Windows precisa estar como **Privada**. Vale também reservar no roteador um
> **IP fixo** para o PC do caixa: o nome `tiudri.local` acompanha sozinho, mas o IP de reserva e os
> QR Codes das mesas (que usam o IP) só não mudam com IP fixo.

### Endereço na rede: `http://tiudri.local`
- O próprio sistema responde pelo nome `tiudri.local` na rede da loja (mDNS, o mesmo jeito que
  impressoras e iPhones se acham). Não precisa configurar roteador nem ter internet.
- Usa a **porta 80**, então não precisa digitar número. A **5000 continua aberta**: favoritos e
  cartões de QR antigos seguem funcionando. Se outro programa já usar a porta 80, fica só a 5000
  (`http://tiudri.local:5000`) e o instalador avisa.
- **Digite com o `http://`** na frente: sem ele, o Chrome faz uma busca no Google. Depois use
  "Adicionar à tela inicial" no menu do navegador.
- Funciona em iPhone, Windows, Mac e na maioria dos Android recentes. Alguns Android não
  entendem `.local`: nesses, use o IP (mostrado em **Config. → Endereço do sistema na rede**).
- Os **QR Codes das mesas usam sempre o IP**, porque são lidos pelo celular de qualquer cliente.
- Em alguns computadores o Windows não divide a porta do nome (UDP 5353) e o `tiudri.local` não
  responde. Solução: **renomear o computador para `tiudri`** (Configurações → Sistema → Sobre →
  Renomear este PC) e reiniciar; aí o próprio Windows responde pelo nome. O diagnóstico abaixo
  detecta isso e faz a troca se você aceitar.
- **O celular não abre?** No PC do caixa, rode `scripts\diagnostico-rede.ps1` (botão direito →
  Executar com o PowerShell). Ele confere versão instalada, serviço, portas, firewall, se a rede está
  como Privada e se o `tiudri.local` responde; mostra os endereços que funcionam e oferece corrigir.
- Para trocar o nome ou a porta, edite `appsettings.json` (`"Rede": { "Nome": "tiudri", "Porta": 80 }`)
  e reinicie o serviço. `"Nome": ""` desliga o nome.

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

### Impressora térmica de 58 mm (JP-58H, POS-58 e parecidas)
Em **Config. → Impressoras → + Adicionar**, escolha o modelo **Térmica 58 mm**: ele já ajusta 32 caracteres
por linha, desliga o corte (essas impressoras não cortam, é só rasgar) e liga o **modo genérico**
(desliga o "modo chinês" que algumas vêm ativado).

- **Pelo USB:** instale o driver do fabricante ("POS-58") ou adicione no Windows uma impressora
  "Generic / Text Only" na porta USB dela. Depois escolha o tipo **USB (instalada no Windows)**.
- **Pelo Bluetooth:** pareie no Windows (Configurações → Bluetooth; senha costuma ser `0000` ou `1234`).
  Em *Mais opções de Bluetooth → Portas COM*, veja a porta de **saída** (ex.: COM5). No sistema, escolha o tipo
  **Bluetooth / porta COM** e a porta.
- Toque em **Testar**. Acentos errados? Marque "Imprimir sem acentos".

Se a impressora for trocada por uma **de rede**, use o tipo "Rede (IP)" com `IP:9100`.

### 4. Cadastrar o cardápio
Com o sistema aberto, clique com o botão direito em `scripts\importar-cardapio.ps1` → **Executar com o PowerShell**.
Ele cadastra categorias, lanches (com ingredientes retiráveis), adicionais, porções e bebidas do cardápio 2026.
Pede o nome e o PIN de um gerente (ou passe `-Gerente "Nome" -Pin 1234`); numa instalação nova,
cadastre antes o primeiro gerente abrindo o sistema. Pode rodar de novo sem duplicar nada. Depois, ajuste pela tela **Cardápio**.

**Adicional novo em todos os lanches de uma vez** (ex.: criou "Cebola" em Cardápio → Adicionais):

```powershell
powershell -ExecutionPolicy Bypass -File .\scripts\habilitar-adicional.ps1 -Adicional "Cebola"
```

Entram os produtos com ingredientes (lanches e cachorros-quentes); porções e bebidas ficam de fora.
Pede o nome e o PIN de um gerente, mostra a lista e pede confirmação. Para escolher categorias: `-Categorias "Lanches de Frango","Cachorro-Quente"`.

### 5. Pedido pelo celular (QR Code nas mesas)

1. Em **Config. → Pedido pelo celular**, informe o nome e a senha do **Wi-Fi dos clientes**, marque
   *Clientes podem pedir pelo celular* e salve.
   - Os clientes usam o mesmo Wi-Fi, mas não conseguem entrar como equipe: só aparecem nomes cadastrados,
     e cada aparelho novo precisa do PIN ou da aprovação do caixa.
2. Deixe o **IP do PC do caixa fixo** (reserva de DHCP no roteador). O endereço vai *dentro* do QR Code;
   se o IP mudar, os cartões param de funcionar. O sistema mostra os endereços que encontrou e você pode
   escolher um no campo *Endereço do sistema na rede*.
3. Clique em **🖨 Cartões das mesas**, **teste o QR de uma mesa com o seu celular** e imprima em A4
   (2 cartões por folha). Recorte e coloque num display de mesa.
4. Alguém levou um cartão ou fotografou o QR para pedir de fora? Use **Gerar novos códigos** e troque os cartões.

> Um único QR Code não consegue conectar no Wi-Fi **e** abrir uma página: é limitação dos celulares.
> Por isso o cartão tem dois. No iPhone e no Android, o QR do Wi-Fi conecta direto pela câmera, sem digitar senha.

**Segurança:** cada mesa tem um código secreto no QR (não dá para pedir por outra mesa trocando o número no
endereço), o cliente só vê o cardápio e a conta da própria mesa, não mexe em preço (troca de ingrediente fica para o
atendente ajustar) e nada vai para a cozinha sem um atendente conferir. Dica: se o roteador permitir, use uma
**rede de convidados** para os clientes, separada da rede do caixa, com acesso ao IP do PC liberado.

### 6. Pix com QR Code e valor
Em **Config. → ⚡ Pix**, escolha o tipo de chave, digite a chave, o nome do recebedor e a cidade
(como estão no banco) e salve. Depois toque em **Testar com R$ 0,01** e pague com o seu celular para
conferir se o nome e a conta estão certos.

- **Fechar conta:** ao tocar em **Pix**, sai **um cupom só** com a conta (itens, taxa, desconto, total) e o
  QR Code com o valor, na impressora do comprovante; a tela mostra o mesmo QR e fica aguardando. O cliente
  escaneia e o valor já vem preenchido; quando o Pix cair no app do banco, toque em **Pix recebido** e
  confirme o fechamento. Como a conta já saiu impressa, **no fim não imprime mais nada** (pagamento só em
  dinheiro ou cartão continua imprimindo o comprovante normal). O botão **Copiar código Pix** serve para
  mandar o "copia e cola" pelo WhatsApp (ex.: retirada).
- **Pré-conta:** sai sem Pix (só a conferência dos itens e do total).
- É um **Pix estático** gerado pelo próprio sistema (padrão BR Code do Banco Central): sem banco, sem
  tarifa, funciona sem internet. O sistema **não** recebe aviso do pagamento: o caixa confere no app.
- Para desligar, apague a chave e salve.

### Backup
Todos os dados ficam em `C:\TiuDriLanches\dados\`. Para fazer backup, pare o serviço
(ou feche o programa) e copie a pasta `dados` inteira.

### Atualizar para uma nova versão
1. Gere de novo com `scripts\publicar.bat`.
2. No PC do caixa: pare o serviço (`services.msc` → Tiu Dri Lanches → Parar),
   copie os arquivos novos por cima de `C:\TiuDriLanches` (**sem apagar a pasta `dados`**) e inicie o serviço.
   O banco é atualizado automaticamente.

---

## Arquitetura

O projeto segue **Clean Architecture** com **DDD** e os princípios **SOLID**, separado em bibliotecas de classes:

```
                         ┌──────────────────────┐
                         │  TiuDri.Presentation │  telas (HTML/CSS/JS) servidas pela API
                         └──────────▲───────────┘
                                    │
┌──────────────────┐        ┌───────┴──────┐        ┌─────────────────────────┐
│ TiuDri.Exception │◄───────│  TiuDri.API  │───────►│  TiuDri.Infrastructure  │
└────────▲─────────┘        └───┬───────┬──┘        └────────────┬────────────┘
         │                      │       ▼                        │
         │                      │  ┌────────────────────┐        │
         ├──────────────────────┼──│ TiuDri.Application │        │
         │                      ▼  └──┬──────────────┬──┘        │
         │      ┌──────────────────────┐             │           │
         │      │ TiuDri.Communication │◄────────────┘           │
         │      └──────────────────────┘             ▼           │
         │                                ┌────────────────────┐ │
         └────────────────────────────────│   TiuDri.Domain    │◄┘
                                          └────────────────────┘
```
As setas mostram quem depende de quem. O **Domain não depende de ninguém** (só das mensagens de erro):
banco, impressora e web ficam nas bordas. O **Communication** também não depende de ninguém: é só o "contrato" do JSON.

| Camada | Responsabilidade | O que tem |
|---|---|---|
| **Domain** | Regras do negócio | Entidades ricas (`Comanda` é a raiz do agregado: itens e pagamentos só mudam por ela), objetos de valor (`ItemAdicional`, `OpcoesDoItem`, `PagamentoInformado`), serviço de domínio `CalculadoraFechamento` (troco/pagamento misto), modelo do cupom, **interfaces** dos repositórios e dos serviços externos (`IDriverImpressora`, `IRelogio`, `INotificador`, `IUsuarioLogado`, `IUnitOfWork`) |
| **Application** | Casos de uso | Um caso de uso por classe, cada um com sua interface (`IFecharComandaUseCase`…), validação com **FluentValidation**, conversão entidade ⇄ JSON (`Mapeamento`), layouts dos cupons e o serviço que escolhe a impressora de cada documento |
| **Infrastructure** | Detalhes técnicos | EF Core + SQLite (`DbContext`, mapeamentos, migrações, repositórios, Unit of Work), drivers de impressão (ESC/POS via USB do Windows, rede, arquivo) |
| **Communication** | Contrato com as telas | Requests e responses (JSON), um arquivo por classe, e os enums próprios da comunicação (`TipoComanda`, `FormaPagamento`…), separados dos do domínio. Um teste garante que os dois continuam iguais |
| **Exception** | Erros do sistema | `TiuDriException` (base) → `ErrorOnValidationException` (400), `NotFoundException` (404), `RegraDeNegocioException` (422), `NaoAutorizadoException` (401) e `MensagensDeErro` |
| **API** | Entrada HTTP | Controllers finos (só chamam o caso de uso), `ExceptionFilter` (converte exceções em respostas), middleware de identificação do aparelho, avisos em tempo real (SSE), `Program.cs` |
| **Presentation** | Telas | HTML, CSS e JavaScript (biblioteca de arquivos estáticos servida pela API na raiz do site) |

### SOLID na prática
- **S**: cada caso de uso faz uma coisa só (`EnviarParaCozinhaUseCase`, `FecharComandaUseCase`…). Controllers só recebem e devolvem.
- **O**: novo tipo de impressora = nova classe `IDriverImpressora`; o resto não muda.
- **L**: os drivers (USB, rede, arquivo) são intercambiáveis pelo serviço de impressão.
- **I**: interfaces pequenas e focadas (um repositório por agregado, `IRelogio`, `INotificador`, `IUnitOfWork`…).
- **D**: Application e Domain dependem de interfaces; as implementações (EF Core, impressoras, SSE) são injetadas pela API.

### DDD na prática
- **Linguagem do negócio** no código: comanda, mesa, balcão, enviar para cozinha, pré-conta, troco.
- **Agregado `Comanda`** protege as regras: não fecha com item não enviado, item na cozinha vira "cancelado" em vez de sumir, alteração de item enviado gera aviso, Pix/cartão não geram troco.
- Entidades com `private set` e métodos de negócio no lugar de propriedades soltas.

## Desenvolvimento

```bash
dotnet run --project src/TiuDri.API        # http://localhost (porta 80 se livre) e http://localhost:5000
dotnet test                                # testes de unidade e de integração
```

Alterou o modelo de dados? Crie uma migração:
```bash
dotnet tool install --global dotnet-ef --version 8.0.11
dotnet ef migrations add NomeDaMudanca --project src/TiuDri.Infrastructure --startup-project src/TiuDri.API -o DataAccess/Migrations
```

### Estrutura
```
src/
  TiuDri.Domain/          Entities, Enums, ValueObjects, Repositories (interfaces), Services (interfaces e domínio), Impressao (cupom)
  TiuDri.Application/     UseCases/<Área>/<CasoDeUso>/ (interface + implementação + validador), Mapeamento, Impressao
  TiuDri.Infrastructure/  DataAccess (DbContext, Configurations, Repositories, Migrations), Impressao (drivers), Services
  TiuDri.Communication/   Requests, Responses, Enums
  TiuDri.Exception/       ExceptionBase, MensagensDeErro
  TiuDri.API/             Controllers, Filters, Middleware, Seguranca, Notificacao, Program.cs
  TiuDri.Presentation/    wwwroot (index.html, css, js)
tests/
  TiuDri.UnitTests/       regras da comanda, troco, cupons, validadores
  TiuDri.WebApi.Tests/    API de ponta a ponta com banco temporário
scripts/                  publicar e instalar no Windows
```

## Próximos passos (fora da 1ª versão)
- Níveis de permissão (quem pode cancelar, mexer em preços, ver relatórios)
- Relatórios e fechamento de caixa
- Emissão fiscal (NFC-e)
