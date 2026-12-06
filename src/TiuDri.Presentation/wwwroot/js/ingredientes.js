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

/** Map { 7 → 2 } → [7, 7]: mesmo formato para adicionais (2 ovos). */
export const idsRepetidos = idsTirados;

/** "Ovo" / "2x Ovo" (igual ao cupom da cozinha). */
export const textoAdicional = (nome, qtd) => qtd > 1 ? `${qtd}x ${nome}` : nome;

/**
 * Adicionais com − / +: dá para pôr 2 ovos, 2 salsichas… `colocados` (Map id → quantidade) é alterado no lugar.
 * @param precoDe função (adicional) → preço de uma unidade (na edição, o da época do pedido).
 */
export function listaAdicionais(adicionais, colocados, aoMudar, precoDe = a => a.preco, maximo = 10) {
  return adicionais.map(a => {
    const qtd = h('span', { class: 'adic-qtd' });
    const total = h('span', { class: 'adic-preco' });
    const menos = h('button', { type: 'button', class: 'btn adic-btn', 'aria-label': `Menos ${a.nome}` }, '−');
    const mais = h('button', { type: 'button', class: 'btn adic-btn', 'aria-label': `Mais ${a.nome}` }, '+');
    const linha = h('div', { class: 'adic-linha' }, h('span', { class: 'adic-nome' }, a.nome), total, menos, qtd, mais);
    const desenhar = () => {
      const n = colocados.get(a.id) ?? 0;
      qtd.textContent = n;
      total.textContent = n > 1 ? `+${moeda(precoDe(a) * n)}` : `+${moeda(precoDe(a))}`;
      linha.classList.toggle('marcado', n > 0);
      menos.disabled = n === 0;
      mais.disabled = n >= maximo;
    };
    const mudar = d => {
      const n = Math.max(0, Math.min(maximo, (colocados.get(a.id) ?? 0) + d));
      if (n) colocados.set(a.id, n); else colocados.delete(a.id);
      desenhar();
      aoMudar?.();
    };
    menos.addEventListener('click', () => mudar(-1));
    mais.addEventListener('click', () => mudar(1));
    // Tocar no nome também põe 1 (alvo maior no celular).
    linha.querySelector('.adic-nome').addEventListener('click', () => mudar(1));
    desenhar();
    return linha;
  });
}
