// Utilitários de interface: criação de elementos, janelas, avisos e formatação.

/** Cria um elemento: h('button', { class: 'x', onclick }, 'Texto', filho...) */
export function h(tag, attrs = {}, ...filhos) {
  const el = document.createElement(tag);
  for (const [k, v] of Object.entries(attrs || {})) {
    if (v === null || v === undefined || v === false) continue;
    if (k.startsWith('on') && typeof v === 'function') el.addEventListener(k.slice(2), v);
    else if (k === 'class') el.className = v;
    else if (k === 'style' && typeof v === 'object') Object.assign(el.style, v);
    else if (k in el && typeof v !== 'string') el[k] = v;
    else el.setAttribute(k, v === true ? '' : v);
  }
  for (const f of filhos.flat(Infinity)) {
    if (f === null || f === undefined || f === false) continue;
    el.append(f instanceof Node ? f : document.createTextNode(String(f)));
  }
  return el;
}

const fmt = new Intl.NumberFormat('pt-BR', { style: 'currency', currency: 'BRL' });
export const moeda = v => fmt.format(Number(v) || 0);

/** Converte "12,50" / "12.50" / "1.234,50" em número. */
export function lerValor(texto) {
  let s = String(texto ?? '').trim().replace(/[R$\s]/g, '');
  if (!s) return 0;
  if (s.includes(',')) s = s.replace(/\./g, '').replace(',', '.');
  const n = Number(s);
  return Number.isFinite(n) ? Math.round(n * 100) / 100 : NaN;
}

export const valorParaCampo = v => (Number(v) || 0).toFixed(2).replace('.', ',');

export const hora = d => new Date(d).toLocaleTimeString('pt-BR', { hour: '2-digit', minute: '2-digit' });
export const dataHora = d => new Date(d).toLocaleString('pt-BR', { day: '2-digit', month: '2-digit', hour: '2-digit', minute: '2-digit' });

/**
 * Aviso rápido. Com <c>acao</c> ({ rotulo, fn }) ganha um botão, ex.: "Desfazer".
 */
export function toast(msg, tipo = 'ok', ms = 3500, acao = null) {
  const t = h('div', { class: `toast ${tipo}` }, h('span', {}, msg),
    acao ? h('button', { class: 'toast-acao', onclick: () => { t.remove(); acao.fn(); } }, acao.rotulo) : null);
  document.getElementById('toasts').append(t);
  setTimeout(() => t.remove(), ms);
  return t;
}

/** Mouse e teclado (computador do balcão). No celular não abrimos o teclado sozinhos: ele cobre metade da tela. */
export const temTeclado = () => window.matchMedia('(pointer: fine)').matches;

/** Mostra o resultado de uma impressão retornada pela API. */
export function avisarImpressao(r) {
  if (!r) return;
  if (r.status === 'Erro') toast('⚠ ' + r.mensagem, 'erro', 8000);
  else if (r.status === 'SemImpressora') toast(r.mensagem, 'aviso', 5000);
  else toast('🖨 ' + r.mensagem);
}

/**
 * Abre uma janela. `conteudo` é um elemento; `acoes` uma lista de botões.
 * Retorna { fechar, corpo }.
 */
/** @param focar 'auto' = foca o 1º campo só no computador; true = sempre (quando é preciso digitar). */
export function janela(titulo, conteudo, acoes = [], { larga = false, aoFechar, focar = 'auto' } = {}) {
  const fundo = h('div', { class: 'janela-fundo' });
  const fechar = () => { fundo.remove(); document.removeEventListener('keydown', esc); aoFechar?.(); };
  const esc = e => { if (e.key === 'Escape') fechar(); };
  const caixa = h('div', { class: 'janela' + (larga ? ' larga' : ''), role: 'dialog' },
    h('div', { class: 'janela-topo' },
      h('h2', {}, titulo),
      h('button', { class: 'btn-icone', 'aria-label': 'Fechar', onclick: fechar }, '✕')),
    h('div', { class: 'janela-corpo' }, conteudo),
    acoes.length ? h('div', { class: 'janela-acoes' }, acoes) : null);
  fundo.append(caixa);
  fundo.addEventListener('mousedown', e => { if (e.target === fundo) fechar(); });
  document.addEventListener('keydown', esc);
  document.body.append(fundo);
  if (focar === true || (focar === 'auto' && temTeclado()))
    setTimeout(() => caixa.querySelector('input:not([type=checkbox]):not([type=radio]), textarea, select')?.focus({ preventScroll: true }), 50);
  return { fechar, corpo: caixa };
}

/** Pergunta sim/não. */
export function confirmar(titulo, mensagem, { textoSim = 'Confirmar', perigo = false } = {}) {
  return new Promise(resolve => {
    let resposta = false;
    const j = janela(titulo, h('p', {}, mensagem), [
      h('button', { class: 'btn', onclick: () => j.fechar() }, 'Voltar'),
      h('button', { class: 'btn ' + (perigo ? 'perigo' : 'primario'), onclick: () => { resposta = true; j.fechar(); } }, textoSim),
    ], { aoFechar: () => resolve(resposta) });
  });
}

/** Pede um texto. Retorna null se cancelar. */
export function perguntar(titulo, rotulo, { valor = '', textoSim = 'OK', obrigatorio = false, max = 200, dica = '' } = {}) {
  return new Promise(resolve => {
    let resposta = null;
    const campo = h('input', { type: 'text', value: valor, maxlength: max, placeholder: dica });
    const ok = () => {
      if (obrigatorio && !campo.value.trim()) { campo.focus(); return; }
      resposta = campo.value.trim(); j.fechar();
    };
    campo.addEventListener('keydown', e => { if (e.key === 'Enter') ok(); });
    const j = janela(titulo, h('label', { class: 'campo' }, rotulo, campo), [
      h('button', { class: 'btn', onclick: () => j.fechar() }, 'Cancelar'),
      h('button', { class: 'btn primario', onclick: ok }, textoSim),
    ], { aoFechar: () => resolve(resposta), focar: true });
  });
}

/** Campo com rótulo. */
export const campo = (rotulo, input, dica) =>
  h('label', { class: 'campo' }, h('span', {}, rotulo), input, dica ? h('small', {}, dica) : null);

/** Desativa o botão enquanto a ação roda, evitando clique duplo (pedido em dobro). */
export async function ocupado(botao, acao) {
  if (botao.disabled) return;
  botao.disabled = true;
  botao.classList.add('carregando');
  try { return await acao(); }
  finally { botao.disabled = false; botao.classList.remove('carregando'); }
}

/** Substitui o conteúdo de um elemento, ignorando valores vazios (null/false). */
export function encher(el, ...filhos) {
  el.replaceChildren(...filhos.flat(Infinity).filter(f => f !== null && f !== undefined && f !== false));
}

let audio;
/** "Plim-plom" curto (Web Audio, sem arquivo de som) para chamados e pedidos de cliente. */
export function tocarAviso() {
  try {
    audio ??= new (window.AudioContext || window.webkitAudioContext)();
    const agora = audio.currentTime;
    [[880, 0], [660, 0.18], [880, 0.5], [660, 0.68]].forEach(([freq, t]) => {
      const osc = audio.createOscillator();
      const vol = audio.createGain();
      osc.type = 'sine';
      osc.frequency.value = freq;
      vol.gain.setValueAtTime(0.0001, agora + t);
      vol.gain.exponentialRampToValueAtTime(0.4, agora + t + 0.02);
      vol.gain.exponentialRampToValueAtTime(0.0001, agora + t + 0.16);
      osc.connect(vol).connect(audio.destination);
      osc.start(agora + t);
      osc.stop(agora + t + 0.18);
    });
  } catch { /* navegador sem áudio: o aviso visual continua */ }
}
