import { h } from './ui.js';

/** Comer aqui / levar / retirada. Levar = espera e leva embalado; retirada = pediu antes e vem buscar. */
export const CONSUMOS = [
  ['Aqui', '🍽 Comer aqui'],
  ['Levar', '🥡 Levar'],
  ['Retirada', '🛍 Retirada'],
];

export const ROTULO_CONSUMO = { Aqui: '🍽 Comer aqui', Levar: '🥡 Para levar', Retirada: '🛍 Retirada' };

/** Três botões lado a lado. Devolve o elemento e uma função que lê a escolha. */
export function seletorConsumo(inicial = 'Aqui', aoMudar = () => {}) {
  let valor = inicial;
  const botoes = CONSUMOS.map(([id, rotulo]) =>
    h('button', { type: 'button', class: 'segmento', onclick: () => { valor = id; marcar(); aoMudar(valor); } }, rotulo));
  const marcar = () => botoes.forEach((b, k) => b.classList.toggle('ativo', CONSUMOS[k][0] === valor));
  marcar();
  return { el: h('div', { class: 'segmentos tres' }, botoes), valor: () => valor };
}

/** Etiqueta para listas e títulos; nada quando é "comer aqui" (o normal). */
export const etiquetaConsumo = consumo =>
  consumo && consumo !== 'Aqui' ? h('span', { class: `etiqueta consumo ${consumo.toLowerCase()}` }, ROTULO_CONSUMO[consumo]) : null;
