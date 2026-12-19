/** Tempo de cozinha (vem de /api/cozinha ou do painel). Mesmas contas do servidor (ModeloDeTempo / TempoDeCozinha). */

/**
 * Minutos previstos para um pedido de `lanches` lanches entrando agora.
 * Com histórico (modelo): tempo fixo + por lanche × lanches + por lanche na fila × fila.
 * Sem histórico suficiente: máx(piso, (fila + lanches) × min por lanche).
 */
export function previsao(cozinha, lanches) {
  const m = cozinha?.modelo;
  if (m) return Math.max(1, Math.round(m.tempoFixo + m.porLanche * Math.max(lanches, 0) + m.porLancheNaFila * cozinha.lanchesNaFila));
  if (!cozinha || cozinha.minutosPorLanche == null) return null;
  return Math.max(cozinha.pisoMinutos ?? 0, Math.ceil((cozinha.lanchesNaFila + Math.max(lanches, 0)) * cozinha.minutosPorLanche));
}

/** Limite que cobre 8 de cada 10 pedidos (só com o modelo). */
export function previsaoAte(cozinha, lanches) {
  const p = previsao(cozinha, lanches);
  return p != null && cozinha?.modelo ? p + Math.ceil(cozinha.modelo.margem80) : null;
}

/** "~14 min (até 18)" */
export function textoPrevisao(cozinha, lanches) {
  const p = previsao(cozinha, lanches);
  if (p == null) return null;
  const ate = previsaoAte(cozinha, lanches);
  return `~${minutos(p)}` + (ate != null && ate > p ? ` (até ${minutos(ate)})` : '');
}

/** Como a conta foi feita, em uma linha. */
export function explicacao(cozinha, lanches) {
  const m = cozinha?.modelo;
  const n = v => String(v).replace('.', ',');
  const r = v => n(Math.round(v * 10) / 10);
  if (m) return `${r(m.tempoFixo)} min de preparo + ${r(m.porLanche)} por lanche`
    + (m.porLancheNaFila > 0 ? ` + ${r(m.porLancheNaFila)} por lanche na fila (${cozinha.lanchesNaFila})` : '')
    + ` · base: ${m.pedidos} pedidos`;
  return `${cozinha.lanchesNaFila} na fila + ${lanches} deste pedido × ${n(cozinha.minutosPorLanche)} min`;
}

export const minutos = n => n < 60 ? `${n} min` : `${Math.floor(n / 60)}h${String(n % 60).padStart(2, '0')}`;

/** Lanches (não bebidas) de uma lista de itens da comanda. */
export const contarLanches = itens => itens.filter(i => !i.bebida).reduce((s, i) => s + i.quantidade, 0);
