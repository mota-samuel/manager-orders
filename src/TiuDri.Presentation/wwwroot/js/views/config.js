import { api, tentar } from '../api.js';
import { h, lerValor, valorParaCampo, janela, campo, confirmar, toast, avisarImpressao, ocupado, dataHora, encher } from '../ui.js';
import { usuarioAtual, mostrarNome } from '../app.js';
import { mostrarPix } from '../pix.js';

let raiz;
const TIPOS_IMP = {
  Windows: 'USB (instalada no Windows)', Serial: 'Bluetooth / porta COM', Rede: 'Rede (IP)', Arquivo: 'Arquivo (teste)',
};

// Modelos conhecidos: escolher um já preenche a largura do papel e as opções certas.
const MODELOS = {
  epson: { rotulo: 'Epson TM-T20X (papel 80 mm)', nome: 'Epson TM-T20X', colunas: 48, cortar: true, generico: false },
  t58: { rotulo: 'Térmica 58 mm (JP-58H, POS-58 e parecidas)', nome: 'Térmica 58 mm', colunas: 32, cortar: false, generico: true },
  outra: { rotulo: 'Outra' },
};
const modeloDe = imp => !imp ? 'epson'
  : imp.colunas === 48 && imp.cortarPapel && !imp.modoGenerico ? 'epson'
  : imp.colunas === 32 && !imp.cortarPapel && imp.modoGenerico ? 't58' : 'outra';

export async function render(app) { raiz = app; await desenhar(); }

async function desenhar() {
  const [cfg, impressoras, destinos, aparelhos, celular, rede, pix, pessoas] = await Promise.all(
    ['/config', '/impressoras', '/destinos', '/dispositivos', '/config/pedido-celular', '/config/rede', '/config/pix', '/pessoas']
      .map(u => tentar(() => api.get(u))));
  if (!cfg || !raiz.isConnected) return;

  encher(raiz, 
    h('h1', {}, 'Configurações'),
    blocoGeral(cfg),
    pix ? blocoPix(pix) : null,
    rede ? blocoRede(rede) : null,
    celular ? blocoCelular(celular) : null,
    blocoImpressoras(impressoras),
    blocoDestinos(destinos, impressoras),
    blocoPessoas(pessoas ?? []),
    blocoAparelhos(aparelhos, pessoas ?? []));
}

function blocoGeral(cfg) {
  const nome = h('input', { type: 'text', value: cfg.nomeLoja, maxlength: 60 });
  const mesas = h('input', { type: 'number', min: 0, max: 200, value: cfg.quantidadeMesas });
  const taxa = h('input', { type: 'text', inputmode: 'decimal', value: valorParaCampo(cfg.taxaServicoPercentual) });
  const rodape = h('input', { type: 'text', value: cfg.mensagemRodape ?? '', maxlength: 120 });
  const slogan = h('input', { type: 'text', value: cfg.slogan ?? '', maxlength: 60 });
  const salvar = h('button', { class: 'btn primario', onclick: () => ocupado(salvar, async () => {
    const r = await tentar(() => api.put('/config', {
      nomeLoja: nome.value, quantidadeMesas: Number(mesas.value) || 0,
      taxaServicoPercentual: lerValor(taxa.value) || 0, mensagemRodape: rodape.value, slogan: slogan.value,
    }));
    if (r) toast('Configurações salvas.');
  }) }, 'Salvar');
  return h('section', { class: 'painel-bloco' },
    h('h2', {}, 'Geral'),
    h('div', { class: 'form-grade' },
      campo('Nome da lanchonete (sai no cupom)', nome),
      campo('Slogan (sai abaixo do nome no cupom)', slogan, 'Ex.: Irmão bem ti vi. Deixe vazio para não imprimir.'),
      campo('Quantidade de mesas', mesas),
      campo('Taxa de serviço (%)', taxa, 'Opcional, cobrada só quando marcada no fechamento. 0 = não usa.'),
      campo('Mensagem no rodapé do cupom', rodape)),
    salvar);
}

const TIPOS_CHAVE = {
  Celular: { rotulo: 'Celular', exemplo: '(19) 99999-9999' },
  Cpf: { rotulo: 'CPF', exemplo: '000.000.000-00' },
  Cnpj: { rotulo: 'CNPJ', exemplo: '00.000.000/0000-00' },
  Email: { rotulo: 'E-mail', exemplo: 'pix@exemplo.com' },
  Aleatoria: { rotulo: 'Chave aleatória', exemplo: '123e4567-e89b-12d3-a456-426614174000' },
};

/** Pix: QR Code com o valor no fechamento (impresso e na tela). */
function blocoPix(p) {
  const tipo = h('select', {}, Object.entries(TIPOS_CHAVE).map(([id, t]) =>
    h('option', { value: id, selected: (p.tipo ?? 'Celular') === id }, t.rotulo)));
  const chave = h('input', { type: 'text', value: p.chaveParaExibir ?? '', maxlength: 77 });
  const nome = h('input', { type: 'text', value: p.nome ?? '', maxlength: 25, placeholder: 'Como aparece no banco' });
  const cidade = h('input', { type: 'text', value: p.cidade ?? '', maxlength: 15, placeholder: 'Ex.: Campinas' });
  const exemplo = () => { chave.placeholder = TIPOS_CHAVE[tipo.value].exemplo; };
  tipo.addEventListener('change', exemplo);
  exemplo();
  const salvar = h('button', { class: 'btn primario', onclick: () => ocupado(salvar, async () => {
    const r = await tentar(() => api.put('/config/pix', { tipo: tipo.value, chave: chave.value, nome: nome.value, cidade: cidade.value }));
    if (!r) return;
    toast(r.ativo ? 'Pix salvo. Faça o teste de R$ 0,01 com o seu celular.' : 'Pix desligado.');
    desenhar();
  }) }, 'Salvar');
  const testar = p.ativo
    ? h('button', { class: 'btn', onclick: () => mostrarPix(0.01, null, { confirmar: false }) }, 'Testar com R$ 0,01')
    : null;
  return h('section', { class: 'painel-bloco' },
    h('h2', {}, '⚡ Pix'),
    h('p', { class: 'sutil' }, 'Com a chave cadastrada, ao tocar em Pix no fechamento da conta, o QR Code com o valor sai impresso ',
      'e aparece na tela. O cliente só confirma no app do banco. ',
      'O sistema não recebe aviso do banco: confira no app se o Pix caiu.'),
    h('div', { class: 'form-grade' },
      campo('Tipo de chave', tipo),
      campo('Chave Pix', chave, 'Deixe vazio para desligar o Pix.'),
      campo('Nome do recebedor', nome, 'Até 25 letras, sem acento. Aparece para o cliente ao pagar.'),
      campo('Cidade', cidade, 'Até 15 letras.')),
    h('div', { class: 'acoes-linha' }, testar, salvar));
}

/** Pedido pelo celular: QR Code em cada mesa, cliente pede e o atendente confere. */
/** Endereço para a equipe abrir o sistema: http://tiudri.local, com o IP de reserva. */
function blocoRede(r) {
  const copiar = texto => navigator.clipboard?.writeText(texto).then(() => toast('Endereço copiado.'), () => {});
  const endereco = texto => h('button', { class: 'endereco-rede', title: 'Copiar', onclick: () => copiar(texto) }, texto);
  return h('section', { class: 'painel-bloco' },
    h('h2', {}, '🌐 Endereço do sistema na rede'),
    r.enderecoPeloNome && r.nomeRespondendo
      ? [h('p', {}, 'Nos celulares da equipe (mesmo Wi-Fi), abra o navegador e digite:'), endereco(r.enderecoPeloNome)]
      : h('p', { class: 'aviso' }, r.problema ?? 'O nome na rede está desligado.'),
    r.enderecosPeloIp.length
      ? h('p', { class: 'sutil' }, 'Se o nome não abrir (acontece em alguns Android), use o IP: ', r.enderecosPeloIp.map((e, i) => [i ? ' ou ' : '', endereco(e)]))
      : h('p', { class: 'aviso' }, 'Este computador não está conectado a uma rede.'),
    h('small', { class: 'sutil' }, 'Digite com o "http://" na frente (sem ele o Chrome faz uma busca no Google). Depois, no menu do navegador, use "Adicionar à tela inicial" para virar um ícone.'));
}

function blocoCelular(c) {
  const ativo = h('input', { type: 'checkbox', checked: c.ativo });
  const wifi = h('input', { type: 'text', value: c.wifiNome ?? '', maxlength: 32, placeholder: 'Nome da rede (SSID)' });
  const senha = h('input', { type: 'text', value: c.wifiSenha ?? '', maxlength: 63, placeholder: 'Vazio = rede aberta' });
  const endereco = h('input', { type: 'text', value: c.enderecoCardapio ?? '', maxlength: 120, placeholder: c.enderecoEmUso, list: 'enderecos-sugeridos' });
  const sugeridos = h('datalist', { id: 'enderecos-sugeridos' }, c.enderecosSugeridos.map(e => h('option', { value: e })));
  const salvar = h('button', { class: 'btn primario', onclick: () => ocupado(salvar, async () => {
    const r = await tentar(() => api.put('/config/pedido-celular', {
      ativo: ativo.checked, codigoEquipe: c.codigoEquipe, wifiNome: wifi.value, wifiSenha: senha.value, enderecoCardapio: endereco.value,
    }));
    if (r) { toast(r.ativo ? 'Pedido pelo celular ligado.' : 'Configurações salvas.'); desenhar(); }
  }) }, 'Salvar');
  return h('section', { class: 'painel-bloco' },
    h('h2', {}, '📱 Pedido pelo celular (QR Code na mesa)'),
    h('p', { class: 'sutil' }, 'Cada mesa recebe um cartão com 2 QR Codes: um conecta o celular no Wi-Fi, o outro abre o cardápio da mesa. ',
      'O pedido do cliente aparece no painel com aviso sonoro; o atendente confere e envia para a cozinha.'),
    h('label', { class: 'check' }, ativo, 'Clientes podem pedir pelo celular'),
    h('div', { class: 'form-grade' },
      campo('Wi-Fi dos clientes', wifi),
      campo('Senha do Wi-Fi', senha),
      campo('Endereço do sistema na rede', endereco,
        `Vai dentro do QR Code. Vazio = ${c.enderecoEmUso}. Use o IP fixo do computador do caixa (veja o README).`),
      sugeridos),
    h('div', { class: 'acoes-linha' },
      salvar,
      h('a', { class: 'btn', href: '#/qrcodes' }, '🖨 Cartões das mesas')));
}

function blocoImpressoras(impressoras) {
  return h('section', { class: 'painel-bloco' },
    h('div', { class: 'cabecalho' },
      h('h2', {}, 'Impressoras'),
      h('button', { class: 'btn', onclick: () => formImpressora(null) }, '+ Adicionar')),
    h('div', { class: 'tabela' }, impressoras.map(i => h('div', { class: 'tabela-linha' },
      h('div', {}, h('strong', {}, i.nome), h('div', { class: 'sutil' }, `${TIPOS_IMP[i.tipo]} · ${i.destino} · ${i.colunas} colunas`)),
      h('div', { class: 'acoes-linha' },
        h('button', { class: 'btn pequeno', onclick: e => ocupado(e.currentTarget, async () => {
          const r = await tentar(() => api.post(`/impressoras/${i.id}/teste`));
          avisarImpressao(r);
        }) }, 'Testar'),
        h('button', { class: 'btn pequeno', onclick: () => formImpressora(i) }, 'Editar'))))));
}

async function formImpressora(imp) {
  const sistema = await tentar(() => api.get('/impressoras/sistema')) ?? { windows: false, impressoras: [], portasSerie: [] };
  const modelo = h('select', {}, Object.entries(MODELOS).map(([k, m]) => h('option', { value: k, selected: modeloDe(imp) === k }, m.rotulo)));
  const nome = h('input', { type: 'text', value: imp?.nome ?? 'Epson TM-T20X', maxlength: 60 });
  const tipo = h('select', {}, Object.entries(TIPOS_IMP).map(([k, v]) =>
    h('option', { value: k, selected: (imp?.tipo ?? 'Windows') === k }, v)));
  const destinoTexto = h('input', { type: 'text', value: imp?.destino ?? '', maxlength: 260 });
  const destinoLista = h('select', {});
  const encherLista = itens => {
    const atual = destinoLista.value || imp?.destino;
    destinoLista.replaceChildren(
      h('option', { value: '' }, itens.length ? '— escolha —' : '(nada encontrado)'),
      ...itens.map(n => h('option', { value: n, selected: atual === n }, n)));
  };
  const colunas = h('input', { type: 'number', min: 20, max: 80, value: imp?.colunas ?? 48 });
  const semAcento = h('input', { type: 'checkbox', checked: !!imp?.removerAcentos });
  const cortar = h('input', { type: 'checkbox', checked: imp ? imp.cortarPapel : true });
  const generico = h('input', { type: 'checkbox', checked: !!imp?.modoGenerico });
  modelo.addEventListener('change', () => {
    const m = MODELOS[modelo.value];
    if (!m.colunas) return;
    colunas.value = m.colunas; cortar.checked = m.cortar; generico.checked = m.generico;
    if (!imp || Object.values(MODELOS).some(x => x.nome === nome.value)) nome.value = m.nome;
  });
  const dica = h('small', {});
  const campoDestino = h('label', { class: 'campo' }, h('span', { id: 'rotulo-destino' }), destinoLista, destinoTexto, dica);

  // Lista do sistema quando há o que listar; senão, digita.
  const usaLista = t => (t === 'Windows' && sistema.windows) || (t === 'Serial' && sistema.portasSerie.length > 0);
  const sync = () => {
    const t = tipo.value;
    if (t === 'Windows') encherLista(sistema.impressoras);
    if (t === 'Serial') encherLista(sistema.portasSerie);
    destinoLista.hidden = !usaLista(t);
    destinoTexto.hidden = usaLista(t);
    campoDestino.querySelector('span').textContent =
      { Windows: 'Impressora do Windows', Serial: 'Porta COM', Rede: 'Endereço IP (e porta)', Arquivo: 'Pasta' }[t];
    destinoTexto.placeholder =
      { Windows: 'Nome exato da impressora no Windows', Serial: 'COM5', Rede: '192.168.0.50:9100', Arquivo: 'impressoes' }[t];
    dica.textContent = {
      Windows: sistema.windows
        ? 'Instale o driver da impressora antes (Epson: TM-T20X; 58 mm: driver "POS-58" do fabricante ou "Generic / Text Only"). Ela aparecerá nesta lista.'
        : 'O sistema não está rodando no Windows, digite o nome manualmente.',
      Serial: 'Bluetooth: pareie a impressora no Windows (Configurações → Bluetooth; senha costuma ser 0000 ou 1234). '
        + 'Depois, em "Mais opções de Bluetooth → Portas COM", veja a porta de SAÍDA e escolha aqui.',
      Rede: '',
      Arquivo: 'Grava os cupons como texto nessa pasta, sem imprimir.',
    }[t];
  };
  tipo.addEventListener('change', sync);
  sync();

  const salvar = h('button', { class: 'btn primario', onclick: () => ocupado(salvar, async () => {
    const destino = usaLista(tipo.value) ? destinoLista.value : destinoTexto.value;
    const corpo = { nome: nome.value, tipo: tipo.value, destino, colunas: Number(colunas.value) || 48,
      removerAcentos: semAcento.checked, cortarPapel: cortar.checked, modoGenerico: generico.checked };
    const r = await tentar(() => imp ? api.put(`/impressoras/${imp.id}`, corpo) : api.post('/impressoras', corpo));
    if (r) { j.fechar(); toast('Impressora salva. Use "Testar" para conferir.'); desenhar(); }
  }) }, 'Salvar');

  const acoes = [h('button', { class: 'btn', onclick: () => j.fechar() }, 'Cancelar'), salvar];
  if (imp) acoes.unshift(h('button', { class: 'btn perigo-leve', style: { marginRight: 'auto' }, onclick: async () => {
    if (!await confirmar('Excluir impressora', `Excluir "${imp.nome}"? Os documentos que saíam nela ficarão sem impressora.`, { textoSim: 'Excluir', perigo: true })) return;
    if (await tentar(() => api.del(`/impressoras/${imp.id}`)) !== undefined) { j.fechar(); desenhar(); }
  } }, 'Excluir'));

  const j = janela(imp ? 'Editar impressora' : 'Nova impressora', h('div', {},
    campo('Modelo', modelo),
    campo('Nome (apelido)', nome),
    campo('Tipo de ligação', tipo),
    campoDestino,
    campo('Caracteres por linha', colunas, 'TM-T20X com papel de 80 mm: 48. Papel de 58 mm: 32.'),
    h('label', { class: 'check' }, cortar, 'Cortar o papel no fim'),
    h('label', { class: 'check' }, semAcento, 'Imprimir sem acentos (use se os acentos saírem errados)'),
    h('label', { class: 'check' }, generico, 'Impressora genérica: desligar o "modo chinês" (use se sair letra chinesa no lugar dos acentos)')), acoes);
}

function blocoDestinos(destinos, impressoras) {
  const linhas = destinos.map(d => {
    const sel = h('select', {},
      h('option', { value: '' }, 'Não imprimir'),
      impressoras.map(i => h('option', { value: i.id, selected: d.impressoraId === i.id }, i.nome)));
    const copias = h('input', { type: 'number', min: 1, max: 5, value: d.copias, class: 'curto' });
    return { d, sel, copias };
  });
  const salvar = h('button', { class: 'btn primario', onclick: () => ocupado(salvar, async () => {
    const r = await tentar(() => api.put('/destinos', linhas.map(l => ({
      tipo: l.d.tipo, impressoraId: l.sel.value ? Number(l.sel.value) : null, copias: Number(l.copias.value) || 1,
    }))));
    if (r !== undefined) toast('Destinos de impressão salvos.');
  }) }, 'Salvar destinos');
  return h('section', { class: 'painel-bloco' },
    h('h2', {}, 'Onde imprimir cada documento'),
    h('div', { class: 'tabela' }, linhas.map(l => h('div', { class: 'tabela-linha destino' },
      h('strong', {}, l.d.rotulo),
      h('div', { class: 'acoes-linha' }, l.sel, h('label', { class: 'copias' }, l.copias, ' cópia(s)'))))),
    salvar);
}

const NIVEIS = {
  Equipe: { rotulo: 'Equipe', texto: 'Só a tela de Pedidos: lançar, enviar, pré-conta. O pagamento é no caixa.' },
  Caixa: { rotulo: 'Caixa', texto: 'Pedidos + receber e fechar conta (também por itens) + histórico. Sem cardápio e configurações.' },
  Gerente: { rotulo: 'Gerente', texto: 'Tudo: fechar conta, histórico, cardápio, configurações, impressoras e aparelhos.' },
};

const telefoneParaExibir = t => !t ? '' : t.length === 11 ? `(${t.slice(0, 2)}) ${t.slice(2, 7)}-${t.slice(7)}`
  : t.length === 10 ? `(${t.slice(0, 2)}) ${t.slice(2, 6)}-${t.slice(6)}` : t;
const etiquetaNivel = n => NIVEIS[n] && n !== 'Equipe' ? h('span', { class: `etiqueta ${n.toLowerCase()}` }, NIVEIS[n].rotulo) : null;
const quando = d => d ? dataHora(d) : 'nunca';

function blocoPessoas(pessoas) {
  return h('section', { class: 'painel-bloco' },
    h('h2', {}, 'Pessoas'),
    h('p', { class: 'sutil' }, 'Quem pode usar o sistema. Num aparelho novo a pessoa escolhe o nome: ',
      h('strong', {}, 'Equipe'), ' espera você aprovar (aviso no topo da tela); ', h('strong', {}, 'Caixa'), ' e ',
      h('strong', {}, 'Gerente'), ' entram com o PIN de 4 números, inclusive neste computador (aqui a equipe entra direto, só com a tela de pedidos).'),
    pessoas.length
      ? h('div', { class: 'tabela' }, pessoas.map(p => h('div', { class: 'tabela-linha' + (p.ativa ? '' : ' inativo') },
        h('div', {},
          h('strong', {}, p.nome, etiquetaNivel(p.nivel)),
          h('div', { class: 'sutil' }, [
            p.telefone ? telefoneParaExibir(p.telefone) : null,
            p.aparelhos ? `${p.aparelhos} aparelho(s) · último acesso ${quando(p.ultimoAcesso)}` : 'nenhum aparelho',
            p.bloqueada ? '🔒 PIN bloqueado (muitas tentativas)' : null,
            p.ativa ? null : 'DESATIVADA',
          ].filter(Boolean).join(' · '))),
        h('div', { class: 'acoes-linha' }, h('button', { class: 'btn pequeno', onclick: () => editarPessoa(p) }, 'Editar')))))
      : h('p', { class: 'vazio' }, 'Ninguém cadastrado ainda. Cadastre a equipe para os celulares poderem entrar.'),
    h('button', { class: 'btn primario', onclick: () => editarPessoa(null) }, '+ Cadastrar pessoa'));
}

function editarPessoa(p) {
  const noCaixa = !!(usuarioAtual()?.local && usuarioAtual()?.gerente);
  const nome = h('input', { type: 'text', value: p?.nome ?? '', maxlength: 40 });
  const telefone = h('input', { type: 'tel', value: telefoneParaExibir(p?.telefone), placeholder: '(19) 99999-0000', maxlength: 20, autocomplete: 'off' });
  const ativa = h('input', { type: 'checkbox', checked: p?.ativa ?? true });
  const pin = h('input', { type: 'password', inputmode: 'numeric', maxlength: 4, autocomplete: 'new-password',
    placeholder: p?.temPin ? '•••• (deixe vazio para manter)' : '4 números' });
  pin.addEventListener('input', () => { pin.value = pin.value.replace(/\D/g, ''); });
  // Celular de gerente cadastra a equipe; caixa e gerente, só neste computador.
  const travado = !noCaixa && p && p.nivel !== 'Equipe';
  let nivel = p?.nivel ?? 'Equipe';
  const descricao = h('small', { class: 'sutil' });
  const campoPin = campo('PIN (4 números)', pin, 'Para entrar num aparelho novo sem depender de aprovação. Não compartilhe.');
  const botoesNivel = Object.entries(NIVEIS).map(([id, n]) => h('button', {
    type: 'button', class: 'segmento', disabled: travado || (!noCaixa && id !== 'Equipe'), onclick: () => { nivel = id; marcar(); },
  }, n.rotulo));
  const marcar = () => {
    botoesNivel.forEach((b, k) => b.classList.toggle('ativo', Object.keys(NIVEIS)[k] === nivel));
    descricao.textContent = !noCaixa && (travado || nivel === 'Equipe')
      ? 'Caixa e gerente só são cadastrados ou alterados por um gerente no computador do caixa.' : NIVEIS[nivel].texto;
    campoPin.hidden = nivel === 'Equipe';
  };
  marcar();

  const salvar = h('button', { class: 'btn primario', disabled: travado, onclick: () => ocupado(salvar, async () => {
    if (nivel !== 'Equipe' && !p?.temPin && !/^\d{4}$/.test(pin.value)) { toast('Defina um PIN de 4 números.', 'aviso'); pin.focus(); return; }
    if (pin.value && !/^\d{4}$/.test(pin.value)) { toast('O PIN deve ter 4 números.', 'aviso'); pin.focus(); return; }
    const corpo = { nome: nome.value, telefone: telefone.value, nivel, ativa: ativa.checked, pin: pin.value || null };
    const r = await tentar(() => p ? api.put(`/pessoas/${p.id}`, corpo) : api.post('/pessoas', corpo));
    if (r !== undefined) { j.fechar(); desenhar(); toast(p ? 'Pessoa atualizada.' : `${nome.value.trim()} cadastrado(a). No celular, é só escolher o nome.`); }
  }) }, 'Salvar');

  const acoes = [h('button', { class: 'btn', onclick: () => j.fechar() }, 'Cancelar'), salvar];
  if (p && !travado) {
    acoes.unshift(h('button', { class: 'btn perigo-leve', style: { marginRight: 'auto' }, onclick: async () => {
      if (!await confirmar('Remover pessoa', `Remover "${p.nome}"? Os aparelhos dela perdem o acesso. Para só suspender, desmarque "Ativa".`, { textoSim: 'Remover', perigo: true })) return;
      if (await tentar(() => api.del(`/pessoas/${p.id}`)) !== undefined) { j.fechar(); desenhar(); }
    } }, 'Remover'));
  }
  const ehEu = p && usuarioAtual()?.pessoaId === p.id;
  const desconectar = p && p.aparelhos > 0 && (!travado || ehEu) ? h('button', { class: 'btn pequeno', onclick: async () => {
    if (!await confirmar('Desconectar aparelhos', `Tirar o acesso de todos os aparelhos de ${p.nome}${ehEu ? ' (menos este)' : ''}? Para entrar de novo, ela escolhe o nome: com PIN ou aprovação.`, { textoSim: 'Desconectar', perigo: true })) return;
    const r = await tentar(() => api.post(`/pessoas/${p.id}/desconectar`));
    if (r) { toast(`${r.aparelhos} aparelho(s) desconectado(s).`); j.fechar(); desenhar(); }
  } }, `Desconectar aparelhos (${p.aparelhos})`) : null;

  const j = janela(p ? 'Pessoa' : 'Cadastrar pessoa', h('div', {},
    campo('Nome', nome, 'Como vai aparecer na lista ao entrar e nos pedidos.'),
    campo('Telefone (opcional)', telefone),
    h('fieldset', {}, h('legend', {}, 'Nível de acesso'), h('div', { class: 'segmentos tres' }, botoesNivel), descricao),
    campoPin,
    p ? h('label', { class: 'check' }, ativa, 'Ativa (desmarque para suspender o acesso em todos os aparelhos)') : null,
    desconectar), acoes);
}

function blocoAparelhos(aparelhos, pessoas) {
  const eu = usuarioAtual()?.id;
  return h('section', { class: 'painel-bloco' },
    h('h2', {}, 'Aparelhos'),
    h('p', { class: 'sutil' }, 'Celulares e computadores com acesso liberado (o aparelho é reconhecido pelo navegador, não pelo IP). ',
      'Aparelhos de antes do cadastro de pessoas continuam funcionando: em "Editar", ligue cada um a uma pessoa.'),
    h('div', { class: 'tabela' }, aparelhos.map(a => h('div', { class: 'tabela-linha' + (a.ativo ? '' : ' inativo') },
      h('div', {},
        h('strong', {}, a.nome, a.id === eu ? ' (este aparelho)' : '', etiquetaNivel(a.nivel)),
        h('div', { class: 'sutil' }, [
          `último acesso ${quando(a.ultimoAcesso)}`,
          a.aprovadoPor ? (a.aprovadoPor === 'PIN' ? 'entrou com PIN' : `aprovado por ${a.aprovadoPor}`) : null,
          a.pessoaId ? null : 'sem pessoa',
          a.ativo ? null : 'BLOQUEADO',
        ].filter(Boolean).join(' · '))),
      h('div', { class: 'acoes-linha' },
        h('button', { class: 'btn pequeno', onclick: () => editarAparelho(a, a.id === eu, pessoas) }, 'Editar'))))));
}

function editarAparelho(a, ehEu, pessoas) {
  const nome = h('input', { type: 'text', value: a.nome, maxlength: 40 });
  const pessoa = h('select', {},
    h('option', { value: '' }, a.pessoaId ? '' : '— nenhuma (aparelho antigo) —'),
    pessoas.filter(p => p.ativa || p.id === a.pessoaId).map(p => h('option', { value: p.id, selected: p.id === a.pessoaId },
      `${p.nome}${p.nivel !== 'Equipe' ? ` (${NIVEIS[p.nivel].rotulo})` : ''}`)));
  if (a.pessoaId) pessoa.firstChild.remove();   // ligado a uma pessoa não volta a "nenhuma"
  const ativo = h('input', { type: 'checkbox', checked: a.ativo, disabled: ehEu });
  // Só o computador do caixa muda o nível de acesso.
  const noCaixa = !!(usuarioAtual()?.local && usuarioAtual()?.gerente);
  let nivel = a.nivel ?? 'Equipe';
  const descricao = h('small', { class: 'sutil' });
  const botoesNivel = Object.entries(NIVEIS).map(([id, n]) => h('button', {
    type: 'button', class: 'segmento', disabled: !noCaixa, onclick: () => { nivel = id; marcarNivel(); },
  }, n.rotulo));
  const marcarNivel = () => {
    botoesNivel.forEach((b, k) => b.classList.toggle('ativo', Object.keys(NIVEIS)[k] === nivel));
    descricao.textContent = noCaixa ? NIVEIS[nivel].texto : 'Só um gerente no computador do caixa pode mudar o nível de acesso.';
  };
  marcarNivel();
  const salvar = h('button', { class: 'btn primario', onclick: () => ocupado(salvar, async () => {
    const pessoaId = Number(pessoa.value) || null;
    if (await tentar(() => api.put(`/dispositivos/${a.id}`, { nome: nome.value, ativo: ativo.checked, nivel, pessoaId })) !== undefined) {
      j.fechar(); desenhar();
      if (ehEu) mostrarNome(pessoaId ? pessoas.find(p => p.id === pessoaId).nome : nome.value.trim());
    }
  }) }, 'Salvar');
  const acoes = [h('button', { class: 'btn', onclick: () => j.fechar() }, 'Cancelar'), salvar];
  if (!ehEu) acoes.unshift(h('button', { class: 'btn perigo-leve', style: { marginRight: 'auto' }, onclick: async () => {
    if (!await confirmar('Remover aparelho', `Remover "${a.nome}"? No próximo acesso, o aparelho pedirá o nome de novo (com PIN ou aprovação).`, { textoSim: 'Remover', perigo: true })) return;
    if (await tentar(() => api.del(`/dispositivos/${a.id}`)) !== undefined) { j.fechar(); desenhar(); }
  } }, 'Remover'));
  // Ligado a uma pessoa, nome e nível vêm do cadastro dela.
  const proprios = h('div', {}, campo('Nome', nome),
    h('fieldset', {}, h('legend', {}, 'Nível de acesso'), h('div', { class: 'segmentos tres' }, botoesNivel), descricao));
  const mostrarProprios = () => { proprios.hidden = !!pessoa.value; };
  pessoa.addEventListener('change', mostrarProprios);
  mostrarProprios();
  const j = janela('Aparelho', h('div', {},
    pessoas.length ? campo('Pessoa', pessoa, 'O aparelho usa o nome e o nível de acesso da pessoa.') : null,
    proprios,
    h('label', { class: 'check' }, ativo, ehEu ? 'Ativo (não dá para bloquear o próprio aparelho)' : 'Ativo (desmarque para bloquear)'),
    a.userAgent ? h('p', { class: 'sutil' }, a.userAgent) : null), acoes);
}
