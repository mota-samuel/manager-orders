/** Tempo de cozinha (vem de /api/cozinha ou do painel). Mesma conta do servidor (TempoDeCozinha). */

/** Minutos previstos para um pedido de `lanches` lanches entrando agora: máx(piso, (fila + lanches) × min por lanche). */
export function previsao(cozinha, lanches) {
  if (!cozinha || cozinha.minutosPorLanche == null) return null;
  return Math.max(cozinha.pisoMinutos ?? 0, Math.ceil((cozinha.lanchesNaFila + Math.max(lanches, 0)) * cozinha.minutosPorLanche));
}

export const minutos = n => n < 60 ? `${n} min` : `${Math.floor(n / 60)}h${String(n % 60).padStart(2, '0')}`;

/** Lanches (não bebidas) de uma lista de itens da comanda. */
export const contarLanches = itens => itens.filter(i => !i.bebida).reduce((s, i) => s + i.quantidade, 0);
