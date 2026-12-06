import { api, tentar } from '../api.js';
import { h, moeda, hora, janela, campo, ocupado, encher } from '../ui.js';

let raiz;

export async function render(app) {
  raiz = app;
  await desenhar();
}

export function aoEvento(evento) {
  if (evento === 'comandas') desenhar();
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
    mesas.push(h('button', {
      class: 'mesa' + (lista.length ? ' ocupada' : ''),
      onclick: () => lista.length ? escolherComanda(n, lista) : abrirComanda('Mesa', n),
    },
      pendentes ? h('span', { class: 'selo' }, pendentes) : null,
      h('span', { class: 'mesa-num' }, n),
      lista.length
        ? h('span', { class: 'mesa-info' }, moeda(total), lista.length > 1 ? ` · ${lista.length} comandas` : '')
        : h('span', { class: 'mesa-info' }, 'livre')));
  }

  encher(raiz, 
    h('div', { class: 'cabecalho' },
      h('h1', {}, 'Pedidos'),
      h('button', { class: 'btn primario', onclick: () => abrirComanda('Balcao') }, '+ Pedido no balcão')),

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
      h('strong', {}, c.cliente || `Comanda #${c.id}`),
      h('strong', {}, moeda(c.total))),
    h('div', { class: 'linha sutil' },
      h('span', {}, `#${c.id} · ${hora(c.abertaEm)} · ${c.abertaPor}`),
      h('span', {}, `${c.qtdItens} ${c.qtdItens === 1 ? 'item' : 'itens'}`)),
    c.qtdPendentes ? h('div', { class: 'aviso-pendente' }, `${c.qtdPendentes} não enviado(s) para a cozinha`) : null);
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
  const cliente = h('input', { type: 'text', maxlength: 40, placeholder: tipo === 'Mesa' ? 'Ex.: João' : 'Ex.: João, moto azul…' });
  const criar = async () => {
    const c = await ocupado(botao, () => tentar(() => api.post('/comandas', { tipo, mesa, cliente: cliente.value })));
    if (c) { j.fechar(); location.hash = `#/comanda/${c.id}`; }
  };
  cliente.addEventListener('keydown', e => { if (e.key === 'Enter') criar(); });
  const botao = h('button', { class: 'btn primario', onclick: criar }, 'Abrir comanda');
  const j = janela(tipo === 'Mesa' ? `Nova comanda · Mesa ${mesa}` : 'Novo pedido no balcão',
    campo('Nome do cliente (opcional)', cliente),
    [h('button', { class: 'btn', onclick: () => j.fechar() }, 'Cancelar'), botao]);
}
