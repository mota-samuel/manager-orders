// Tirar ingredientes de um lanche: usado pelo garçom (comanda) e pelo cliente (QR Code da mesa).
// Um ingrediente pode vir mais de uma vez (Hambúrguer Duplo = 2 hambúrgueres): cada toque tira mais 1.
import { h, moeda } from './ui.js';

/** Como sai na cozinha (igual ao servidor): "Cebola", "Hambúrguer" (todos) ou "1 de 2 Hambúrguer". */
export const textoRetirada = (nome, tirar, total) => tirar < total ? `${tirar} de ${total} ${nome}` : nome;

/** [10, 10, 12] → Map { 10 → 2, 12 → 1 } (a API repete o id para cada unidade tirada). */
export const contarIds = ids => (ids ?? []).reduce((m, id) => m.set(id, (m.get(id) ?? 0) + 1), new Map());

/** Map { 10 → 2 } → [10, 10] */
export const idsTirados = tirados => [...tirados].flatMap(([id, n]) => Array(n).fill(id));

/**
 * Quanto o lanche fica mais barato (por unidade) com o que foi tirado. Nunca passa do preço.
 * @param descontoDe função (ingrediente) → desconto por unidade (permite manter o valor da época na edição).
 */
export function descontoTotal(ingredientes, tirados, preco, descontoDe = i => i.descontoAoTirar ?? 0) {
  const total = ingredientes.reduce((s, i) => s + (tirados.get(i.id) ?? 0) * descontoDe(i), 0);
  return Math.min(Math.round(total * 100) / 100, preco);
}

/**
 * Botões "toque para tirar". `tirados` (Map id → quantidade) é alterado no lugar; `aoMudar` é chamado a cada toque.
 * Ingrediente único: liga/desliga. Com quantidade (2×): tira 1, tira 2…, e o próximo toque devolve todos.
 */
export function chipsIngredientes(ingredientes, tirados, aoMudar, descontoDe = i => i.descontoAoTirar ?? 0) {
  return h('div', { class: 'chips' }, ingredientes.map(i => {
    const total = i.quantidade ?? 1;
    const chip = h('button', { type: 'button', class: 'chip-ing' });
    const desenhar = () => {
      const n = tirados.get(i.id) ?? 0;
      const desconto = descontoDe(i);
      chip.classList.toggle('tirado', n > 0 && n === total);
      chip.classList.toggle('parcial', n > 0 && n < total);
      chip.setAttribute('aria-pressed', String(n > 0));
      chip.replaceChildren(...[
        total > 1 && n === 0 ? `${total}× ${i.nome}` : n > 0 && n < total ? `${i.nome}: tira ${n} de ${total}` : i.nome,
        n > 0 && desconto > 0 ? h('small', { class: 'chip-desconto' }, `−${moeda(n * desconto)}`) : null,
      ].filter(Boolean));
    };
    chip.addEventListener('click', () => {
      const n = ((tirados.get(i.id) ?? 0) + 1) % (total + 1);
      if (n) tirados.set(i.id, n); else tirados.delete(i.id);
      desenhar();
      aoMudar?.();
    });
    desenhar();
    return chip;
  }));
}
