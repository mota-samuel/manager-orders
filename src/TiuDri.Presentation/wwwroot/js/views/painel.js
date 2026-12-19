import { api, tentar } from '../api.js';
import { h, moeda, hora, janela, campo, ocupado, encher, toast } from '../ui.js';
import { minutos, textoPrevisao } from '../cozinha.js';
import { CHAVE_ABRIR_CARDAPIO } from './comanda.js';
import { seletorConsumo, etiquetaConsumo } from '../consumo.js';

let raiz;
let relogio;   // redesenha a cada minuto para atualizar o "há X min"

/** "há 12 min" desde o último envio para a cozinha. */
const ha = d => {
  if (!d) return null;
  const min = Math.max(0, Math.floor((Date.now() - new Date(d)) / 60000));
  return min < 60 ? `${min} min` : `${Math.floor(min / 60)}h${String(min % 60).padStart(2, '0')}`;
};

export async function render(app) {
  raiz = app;
  clearInterval(relogio);
  relogio = setInterval(() => { if (raiz.isConnected) desenhar(); else clearInterval(relogio); }, 60000);
  await desenhar();
}

export function aoEvento(evento) {
  if (evento === 'comandas' || evento === 'chamados') desenhar();
}

const TEXTO_CHAMADO = { Garcom: '🙋 Chamou o garçom', Conta: '🧾 Pediu a conta' };

async function atender(botao, id) {
  await ocupado(botao, () => tentar(() => api.post(`/chamados/${id}/atender`)));
  desenhar();
}

/** Faixa no topo: quem chamou e quais mesas pediram pelo celular (precisam ser conferidas e enviadas). */
function blocoChamados(dados) {
  const doCliente = dados.comandas.filter(c => c.qtdDoCliente > 0);
  if (!dados.chamados.length && !doCliente.length) return null;
  return h('section', { class: 'chamados' },
    dados.chamados.map(ch => h('div', { class: 'chamado' },
      h('div', { class: 'chamado-texto' },
        h('strong', {}, `Mesa ${ch.mesa} · ${TEXTO_CHAMADO[ch.tipo] ?? ch.tipo}`),
        h('small', { class: 'sutil' }, `às ${hora(ch.criadoEm)}`)),
      h('button', { class: 'btn sucesso', onclick: e => atender(e.currentTarget, ch.id) }, '✓ Atendido'))),
    doCliente.map(c => h('div', { class: 'chamado cliente' },
      h('div', { class: 'chamado-texto' },
        h('strong', {}, `${c.mesa ? `Mesa ${c.mesa}` : 'Balcão'} · 📱 ${c.qtdDoCliente} ${c.qtdDoCliente === 1 ? 'item pedido' : 'itens pedidos'} pelo celular`),
        h('small', { class: 'sutil' }, 'Confira e envie para a cozinha.')),
      h('a', { class: 'btn primario', href: `#/comanda/${c.id}` }, 'Conferir'))));
}

async function pronto(botao, id) {
  const r = await ocupado(botao, () => tentar(() => api.post(`/comandas/${id}/pronto`)));
  if (r) { toast(`Pronto: ${r.identificacao}`); desenhar(); }
}

/** Pelo modelo: quanto falta para ficar pronto, ou quanto já passou do previsto. */
function restante(p) {
  if (!p.previstoEm) return null;
  const falta = Math.round((new Date(p.previstoEm) - Date.now()) / 60000);
  return falta >= 0
    ? h('small', { class: 'sutil' }, ` · falta ~${minutos(falta)}`)
    : h('small', { class: 'atrasado' }, ` · ${minutos(-falta)} além do previsto`);
}

/** Tempo médio por lanche, previsão de um pedido novo e a fila da cozinha (com botão Pronto). */
function blocoCozinha(dados) {
  const k = dados.cozinha;
  if (!k) return null;
  const n = v => String(Math.round(v * 10) / 10).replace('.', ',');
  const media = k.modelo || k.minutosPorLanche != null
    ? h('div', { class: 'cozinha-tempo' },
        k.modelo
          ? h('span', {}, '⏱ ', h('strong', {}, `${n(k.modelo.tempoFixo)} min`), ' + ', h('strong', {}, n(k.modelo.porLanche)), ' por lanche',
              k.modelo.porLancheNaFila > 0 ? [' + ', h('strong', {}, n(k.modelo.porLancheNaFila)), ' por lanche na fila'] : null)
          : h('span', {}, '⏱ ', h('strong', {}, `${n(k.minutosPorLanche)} min`), ' por lanche'),
        h('span', {}, '🍳 ', h('strong', {}, k.lanchesNaFila), k.lanchesNaFila === 1 ? ' lanche na fila' : ' lanches na fila'),
        h('span', {}, 'Pedido novo (1 lanche): ', h('strong', {}, textoPrevisao(k, 1))),
        h('small', { class: 'sutil' }, k.modelo
          ? `previsão estatística com ${k.modelo.pedidos} pedidos (últimos 60 dias, recentes pesam mais); "até" = 8 em cada 10 saem antes`
          : `média de ${k.pedidosConsiderados} pedido(s) ${k.soDoDia ? 'de hoje' : 'das últimas 2 h'} · com 20 pedidos prontos a previsão fica mais precisa`))
    : h('div', { class: 'cozinha-tempo' }, h('small', { class: 'sutil' },
        '⏱ O tempo médio aparece depois que os primeiros pedidos forem marcados como ✓ Pronto.'));
  return h('section', { class: 'cozinha' },
    media,
    k.fila.map(p => h('div', { class: 'fila-item' },
      h('a', { class: 'fila-texto', href: `#/comanda/${p.comandaId}` },
        h('strong', {}, p.identificacao),
        p.contaFechada ? h('span', { class: 'etiqueta caixa' }, 'PAGO') : null,
        h('small', { class: 'sutil' }, ` ${p.lanches} ${p.lanches === 1 ? 'lanche' : 'lanches'} · há ${ha(p.enviadoEm)}`),
        restante(p)),
      h('button', { class: 'btn sucesso', onclick: e => pronto(e.currentTarget, p.comandaId) }, '✓ Pronto'))));
}

async function desenhar() {
  const dados = await tentar(() => api.get('/painel'));
  if (!dados || !raiz.isConnected) return;

  const balcao = dados.comandas.filter(c => c.tipo === 'Balcao');
  const porMesa = new Map();
  for (const c of dados.comandas.filter(c => c.tipo === 'Mesa')) {
    if (!porMesa.has(c.mesa)) porMesa.set(c.mesa, []);
    porMesa.get(c.mesa).push(c);
  }

  const mesas = [];
  for (let n = 1; n <= dados.quantidadeMesas; n++) {
    const lista = porMesa.get(n) || [];
    const total = lista.reduce((s, c) => s + c.total, 0);
    const pendentes = lista.reduce((s, c) => s + c.qtdPendentes, 0);
    const alerta = lista.some(c => c.qtdDoCliente > 0) || dados.chamados.some(ch => ch.mesa === n);
    const envio = lista.map(c => c.ultimoEnvioEm).filter(Boolean).sort().at(-1);
    mesas.push(h('button', {
      class: 'mesa' + (lista.length ? ' ocupada' : '') + (alerta ? ' alerta' : ''),
      onclick: () => lista.length ? escolherComanda(n, lista) : abrirComanda('Mesa', n),
    },
      pendentes ? h('span', { class: 'selo' }, pendentes) : null,
      h('span', { class: 'mesa-num' }, n),
      lista.length
        ? h('span', { class: 'mesa-info' }, moeda(total), lista.length > 1 ? ` · ${lista.length} comandas` : '')
        : h('span', { class: 'mesa-info' }, 'livre'),
      envio ? h('span', { class: 'mesa-tempo', title: 'Desde o último envio para a cozinha' }, `🕒 ${ha(envio)}`) : null));
  }

  encher(raiz, 
    h('div', { class: 'cabecalho' },
      h('h1', {}, 'Pedidos'),
      h('button', { class: 'btn primario', onclick: () => abrirComanda('Balcao') }, '+ Pedido no balcão')),

    blocoChamados(dados),
    blocoCozinha(dados),

    h('section', {},
      h('h2', {}, 'Balcão ', h('span', { class: 'contador' }, balcao.length)),
      balcao.length
        ? h('div', { class: 'lista-cards' }, balcao.map(cardComanda))
        : h('p', { class: 'vazio' }, 'Nenhum pedido de balcão aberto.')),

    h('section', {},
      h('h2', {}, 'Mesas'),
      dados.quantidadeMesas
        ? h('div', { class: 'grade-mesas' }, mesas)
        : h('p', { class: 'vazio' }, 'Nenhuma mesa configurada. Defina a quantidade em Config.')));
}

function cardComanda(c) {
  return h('a', { class: 'card-comanda', href: `#/comanda/${c.id}` },
    h('div', { class: 'linha' },
      h('strong', {}, c.cliente || `Comanda #${c.id}`, etiquetaConsumo(c.consumo)),
      h('strong', {}, moeda(c.total))),
    h('div', { class: 'linha sutil' },
      h('span', {}, `#${c.id} · ${hora(c.abertaEm)} · ${c.abertaPor}`, c.ultimoEnvioEm ? ` · 🕒 ${ha(c.ultimoEnvioEm)}` : ''),
      h('span', {}, `${c.qtdItens} ${c.qtdItens === 1 ? 'item' : 'itens'}`)),
    c.qtdDoCliente ? h('div', { class: 'aviso-pendente' }, `📱 ${c.qtdDoCliente} pedido(s) pelo celular para conferir`) : null,
    c.qtdPendentes > c.qtdDoCliente ? h('div', { class: 'aviso-pendente' }, `${c.qtdPendentes - c.qtdDoCliente} não enviado(s) para a cozinha`) : null);
}

function escolherComanda(mesa, lista) {
  const j = janela(`Mesa ${mesa}`, h('div', { class: 'lista-cards' },
    lista.map(c => {
      const card = cardComanda(c);
      card.addEventListener('click', () => j.fechar());
      return card;
    })),
  [h('button', { class: 'btn primario', onclick: () => { j.fechar(); abrirComanda('Mesa', mesa); } }, '+ Nova comanda nesta mesa')]);
}

export function abrirComanda(tipo, mesa) {
  // Mesa: abre na hora e já mostra o cardápio. O nome do cliente, se quiser, vai depois em "Mesa / cliente".
  if (tipo === 'Mesa') return abrirMesa(mesa);
  const cliente = h('input', { type: 'text', maxlength: 40, placeholder: tipo === 'Mesa' ? 'Ex.: João' : 'Ex.: João, moto azul…' });
  const consumo = seletorConsumo('Aqui');
  const criar = async () => {
    const c = await ocupado(botao, () => tentar(() => api.post('/comandas', { tipo, mesa, cliente: cliente.value, consumo: consumo.valor() })));
    if (c) { j.fechar(); location.hash = `#/comanda/${c.id}`; }
  };
  cliente.addEventListener('keydown', e => { if (e.key === 'Enter') criar(); });
  const botao = h('button', { class: 'btn primario', onclick: criar }, 'Abrir comanda');
  const j = janela(tipo === 'Mesa' ? `Nova comanda · Mesa ${mesa}` : 'Novo pedido no balcão',
    h('div', {},
      h('fieldset', {}, h('legend', {}, 'Onde vai comer?'), consumo.el,
        h('small', { class: 'sutil' }, 'Levar: espera e leva embalado. Retirada: pediu antes e vem buscar depois.')),
      campo('Nome do cliente (opcional)', cliente)),
    [h('button', { class: 'btn', onclick: () => j.fechar() }, 'Cancelar'), botao]);
}

async function abrirMesa(mesa) {
  const c = await tentar(() => api.post('/comandas', { tipo: 'Mesa', mesa }));
  if (!c) return;
  sessionStorage.setItem(CHAVE_ABRIR_CARDAPIO, String(c.id));
  location.hash = `#/comanda/${c.id}`;
}
