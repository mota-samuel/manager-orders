import { api, tentar } from '../api.js';
import { h, moeda, hora, encher } from '../ui.js';

let raiz, dataSel;

const hoje = () => {
  const d = new Date();
  return `${d.getFullYear()}-${String(d.getMonth() + 1).padStart(2, '0')}-${String(d.getDate()).padStart(2, '0')}`;
};
const FORMA = { Dinheiro: 'Dinheiro', Pix: 'Pix', Cartao: 'Cartão' };

export async function render(app) {
  raiz = app;
  dataSel ??= hoje();
  await desenhar();
}

export function aoEvento(evento) { if (evento === 'comandas') desenhar(); }

async function desenhar() {
  const d = await tentar(() => api.get(`/historico?data=${dataSel}`));
  if (!d || !raiz.isConnected) return;
  const data = h('input', { type: 'date', value: dataSel, max: hoje() });
  data.addEventListener('change', () => { if (data.value) { dataSel = data.value; desenhar(); } });

  encher(raiz, 
    h('div', { class: 'cabecalho' }, h('h1', {}, 'Histórico'), data),
    h('div', { class: 'cartoes-resumo' },
      h('div', { class: 'cartao' }, h('small', {}, 'Total vendido'), h('strong', {}, moeda(d.totalVendido))),
      ...['Dinheiro', 'Pix', 'Cartao'].map(f => h('div', { class: 'cartao' },
        h('small', {}, FORMA[f]), h('strong', {}, moeda(d.porForma.find(x => x.forma === f)?.total ?? 0)))),
      h('div', { class: 'cartao' }, h('small', {}, 'Contas fechadas'), h('strong', {}, d.qtdFechadas)),
      h('div', { class: 'cartao' }, h('small', {}, 'Canceladas'), h('strong', {}, d.qtdCanceladas))),
    d.comandas.length
      ? h('div', { class: 'lista-cards' }, d.comandas.map(c => h('a', { class: 'card-comanda', href: `#/comanda/${c.id}` },
        h('div', { class: 'linha' },
          h('strong', {}, c.identificacao),
          h('strong', { class: c.status === 'Cancelada' ? 'riscado' : '' }, moeda(c.total))),
        h('div', { class: 'linha sutil' },
          h('span', {}, `#${c.id} · ${hora(c.fechadaEm ?? c.canceladaEm)}`),
          h('span', {}, c.status === 'Cancelada'
            ? h('span', { class: 'etiqueta cancelado' }, 'Cancelada')
            : c.pagamentos.map(p => FORMA[p.forma]).join(' + '))))))
      : h('p', { class: 'vazio' }, 'Nenhuma conta fechada ou cancelada neste dia.'));
}
