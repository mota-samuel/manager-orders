import { api, tentar } from '../api.js';
import { h, moeda, lerValor, valorParaCampo, campo, toast, avisarImpressao, ocupado, encher, temTeclado } from '../ui.js';
import { etiquetaConsumo } from '../consumo.js';
import { mostrarPix } from '../pix.js';
import { previsao, contarLanches, textoPrevisao } from '../cozinha.js';

const FORMAS = [
  { id: 'Dinheiro', rotulo: '💵 Dinheiro', tecla: 'D' },
  { id: 'Pix', rotulo: '⚡ Pix', tecla: 'P' },
  { id: 'Cartao', rotulo: '💳 Cartão', tecla: 'C' },
];
const NOTAS = [10, 20, 50, 100, 200];

/** Notas que o cliente provavelmente vai entregar: as que cobrem o que falta (no máximo 3). */
export function notasProvaveis(falta) {
  if (!(falta > 0)) return [];
  return NOTAS.filter(n => n > falta).slice(0, 3);
}

let teclas = null;   // atalhos do teclado enquanto a tela está aberta
export function aoSair() {
  if (teclas) document.removeEventListener('keydown', teclas);
  teclas = null;
}
const rotuloForma = id => FORMAS.find(f => f.id === id)?.rotulo ?? id;
const centavos = v => Math.round(v * 100);
const MAX_PESSOAS = 50;

/** 100,00 / 3 → [{pessoas: 2, valor: 33.33}, {pessoas: 1, valor: 33.34}] (mesma regra do cupom). */
export function dividir(total, pessoas) {
  const c = centavos(total);
  if (pessoas < 1 || c <= 0) return [];
  const base = Math.floor(c / pessoas);
  const sobra = c - base * pessoas;
  return [
    pessoas - sobra > 0 ? { pessoas: pessoas - sobra, valor: base / 100 } : null,
    sobra > 0 ? { pessoas: sobra, valor: (base + 1) / 100 } : null,
  ].filter(Boolean);
}

export async function render(app, id) {
  const [c, painel] = await Promise.all([tentar(() => api.get(`/comandas/${id}`)), tentar(() => api.get('/painel'))]);
  if (!c || !painel) return;
  if (c.status !== 'Aberta') { location.hash = `#/comanda/${id}`; return; }

  const ativos = c.itens.filter(i => i.status !== 'Cancelado');
  const emAberto = ativos.filter(i => i.parcial == null);
  const pendentes = emAberto.filter(i => i.status === 'Pendente').length;
  // Previsão para avisar o cliente que pagou antes: (fila + lanches dele) × min por lanche.
  const lanchesNovos = contarLanches(emAberto.filter(i => i.status === 'Pendente'));
  const prev = lanchesNovos ? previsao(painel?.cozinha, lanchesNovos) : null;

  // 'conta' = fecha tudo o que falta; 'itens' = recebe só os itens marcados (cada um paga o seu).
  let modo = 'conta';
  let pessoas = 1;
  // Itens marcados no "por itens": id → unidades a pagar (ex.: 1 dos 2 X-Bacon da mesma linha).
  const selecionados = new Map();
  const unidades = i => selecionados.get(i.id) ?? 0;
  const valorDe = i => Math.round(i.total / i.quantidade * unidades(i) * 100) / 100;
  // Para a API: ids marcados e, só dos pagos em parte, quantas unidades.
  const escolha = () => ({
    itemIds: [...selecionados.keys()],
    quantidades: Object.fromEntries(emAberto.filter(i => selecionados.has(i.id) && unidades(i) < i.quantidade).map(i => [i.id, unidades(i)])),
  });
  const pagamentos = [];
  const pct = painel.taxaServicoPercentual;

  const chkTaxa = h('input', { type: 'checkbox' });
  const desconto = h('input', { type: 'text', inputmode: 'decimal', placeholder: '0,00' });
  const valor = h('input', { type: 'text', inputmode: 'decimal', class: 'valor-grande' });
  const blocoItens = h('div', { class: 'resumo-itens' });
  const resumo = h('div', { class: 'totais' });
  const blocoDivisao = h('div', { class: 'divisao' });
  const lista = h('div', { class: 'lista-pagamentos' });
  const rapidos = h('div', { class: 'notas-rapidas' });
  const confirmar = h('button', { class: 'btn sucesso grande', onclick: () => concluir() });
  const botoesModo = {
    conta: h('button', { class: 'segmento', onclick: () => trocarModo('conta') }, 'Conta inteira'),
    itens: h('button', { class: 'segmento', onclick: () => trocarModo('itens') }, 'Por itens'),
  };

  const itensDaBase = () => modo === 'conta' ? emAberto : emAberto.filter(i => selecionados.has(i.id));
  const valorNaBase = i => modo === 'conta' ? i.total : valorDe(i);
  const base = () => modo === 'conta' ? c.subtotalEmAberto : itensDaBase().reduce((s, i) => s + valorDe(i), 0);
  // Taxa de serviço só sobre o que é para comer aqui (levar/retirada não tem serviço de mesa).
  const aqui = i => (i.consumo ?? 'Aqui') === 'Aqui';
  const baseTaxa = () => itensDaBase().filter(aqui).reduce((s, i) => s + valorNaBase(i), 0);
  const temAqui = emAberto.some(aqui);
  const temOutros = emAberto.some(i => !aqui(i));

  const calcular = () => {
    const subtotal = base();
    const taxa = chkTaxa.checked ? Math.round(baseTaxa() * pct) / 100 : 0;
    const desc = lerValor(desconto.value);
    const total = subtotal + taxa - (Number.isNaN(desc) ? 0 : desc);
    const pago = pagamentos.reduce((s, p) => s + p.valor, 0);
    const semTroco = pagamentos.filter(p => p.forma !== 'Dinheiro').reduce((s, p) => s + p.valor, 0);
    const falta = Math.max(0, total - pago);
    const troco = Math.max(0, pago - total);
    let erro = null;
    if (modo === 'itens' && selecionados.size === 0) erro = 'Marque os itens que esta pessoa vai pagar.';
    else if (Number.isNaN(desc) || desc < 0) erro = 'Desconto inválido.';
    else if (total < 0) erro = 'O desconto é maior que a conta.';
    else if (centavos(semTroco) > centavos(total)) erro = 'Pix/cartão passam do total. Só dinheiro pode gerar troco.';
    return { subtotal, taxa, desc: Number.isNaN(desc) ? 0 : desc, total, pago, falta, troco, erro };
  };

  const desenharItens = () => encher(blocoItens, ativos.map(i => {
    const pago = i.parcial != null;
    const marcavel = modo === 'itens' && !pago && i.status !== 'Pendente';
    const texto = h('span', {}, `${i.quantidade}x ${i.nomeProduto}`,
      i.consumo !== c.consumo ? etiquetaConsumo(i.consumo ?? 'Aqui') ?? h('span', { class: 'etiqueta consumo' }, '🍽 Comer aqui') : null,
      pago ? h('span', { class: 'etiqueta pago' }, `✓ pago (parcial ${i.parcial})`) : null,
      !pago && i.status === 'Pendente' ? h('span', { class: 'etiqueta pendente' }, 'não enviado') : null);
    if (!marcavel) return h('div', { class: 'linha' + (pago ? ' item-pago' : '') }, texto, h('span', {}, moeda(i.total)));
    const chk = h('input', { type: 'checkbox', checked: selecionados.has(i.id) });
    chk.addEventListener('change', () => { chk.checked ? selecionados.set(i.id, i.quantidade) : selecionados.delete(i.id); atualizar(); });
    const linha = h('label', { class: 'check linha selecionavel' }, chk, texto,
      h('span', { class: 'valor' }, moeda(selecionados.has(i.id) ? valorDe(i) : i.total)));
    // Mais de uma unidade na linha: escolhe quantas esta pessoa paga.
    if (!selecionados.has(i.id) || i.quantidade < 2) return linha;
    const mudar = d => { selecionados.set(i.id, Math.min(i.quantidade, Math.max(1, unidades(i) + d))); atualizar(); };
    return h('div', { class: 'item-unidades' }, linha,
      h('div', { class: 'linha pagar-unidades' },
        h('span', { class: 'sutil' }, 'Pagar'),
        h('div', { class: 'stepper' },
          h('button', { class: 'btn', 'aria-label': 'Menos unidades', disabled: unidades(i) <= 1, onclick: () => mudar(-1) }, '−'),
          h('span', { class: 'qtd' }, `${unidades(i)} de ${i.quantidade}`),
          h('button', { class: 'btn', 'aria-label': 'Mais unidades', disabled: unidades(i) >= i.quantidade, onclick: () => mudar(1) }, '+'))));
  }));

  const desenharDivisao = total => {
    const partes = dividir(total, pessoas);
    const usar = v => { valor.value = valorParaCampo(v); valor.focus(); };
    encher(blocoDivisao,
      h('div', { class: 'linha' },
        h('strong', {}, 'Dividir por pessoas'),
        h('div', { class: 'stepper' },
          h('button', { class: 'btn', 'aria-label': 'Menos pessoas', onclick: () => { if (pessoas > 1) { pessoas--; atualizar(false); } } }, '−'),
          h('span', { class: 'qtd' }, String(pessoas)),
          h('button', { class: 'btn', 'aria-label': 'Mais pessoas', onclick: () => { if (pessoas < MAX_PESSOAS) { pessoas++; atualizar(false); } } }, '+'))),
      pessoas > 1 && partes.length
        ? h('div', { class: 'partes' }, partes.map(p => h('button', {
            class: 'btn parte', title: 'Usar este valor no pagamento', onclick: () => usar(p.valor),
          }, partes.length === 1 ? 'Cada um paga ' : `${p.pessoas} ${p.pessoas === 1 ? 'paga' : 'pagam'} `, h('strong', {}, moeda(p.valor)))))
        : h('small', { class: 'sutil' }, 'Toque em + para ver quanto cada um paga.'),
      pessoas > 1 && partes.length
        ? h('button', { class: 'btn', onclick: e => imprimirDivisao(e.currentTarget) }, `🖨 Conferência dividida por ${pessoas}`)
        : null);
  };

  const atualizar = (preencherValor = true) => {
    const k = calcular();
    Object.entries(botoesModo).forEach(([m, b]) => b.classList.toggle('ativo', m === modo));
    desenharItens();
    encher(resumo,
      c.jaRecebido > 0 ? h('div', { class: 'linha sutil' }, h('span', {}, `Já pago (${c.parciais.length} parcial${c.parciais.length > 1 ? 'is' : ''})`), h('span', {}, moeda(c.jaRecebido))) : null,
      h('div', { class: 'linha' }, h('span', {}, modo === 'itens' ? 'Itens marcados' : (c.jaRecebido > 0 ? 'Em aberto' : 'Subtotal')), h('span', {}, moeda(k.subtotal))),
      k.taxa ? h('div', { class: 'linha' }, h('span', {}, `Taxa de serviço (${pct}%)`), h('span', {}, moeda(k.taxa))) : null,
      k.desc ? h('div', { class: 'linha' }, h('span', {}, 'Desconto'), h('span', {}, '-' + moeda(k.desc))) : null,
      h('div', { class: 'linha total' }, h('span', {}, modo === 'itens' ? 'A receber' : 'Total'), h('span', {}, moeda(k.total))),
      pagamentos.length ? h('div', { class: 'linha' }, h('span', {}, 'Recebido'), h('span', {}, moeda(k.pago))) : null,
      k.falta > 0 && pagamentos.length ? h('div', { class: 'linha falta' }, h('span', {}, 'Falta'), h('span', {}, moeda(k.falta))) : null,
      k.troco > 0 ? h('div', { class: 'linha troco' }, h('span', {}, 'TROCO'), h('span', {}, moeda(k.troco))) : null,
      k.erro ? h('p', { class: 'aviso' }, k.erro) : null,
      // Pagou antes (balcão): o que não foi para a cozinha vai agora, com PAGO no cupom.
      modo === 'conta' && pendentes ? h('p', { class: 'aviso pago-antes' },
        `🍳 ${pendentes} item(ns) ainda não foram para a cozinha: saem ao confirmar, com PAGO no cupom.`,
        prev ? h('strong', {}, ` Previsão: ${textoPrevisao(painel.cozinha, lanchesNovos)}.`) : null) : null);
    desenharDivisao(k.total);
    encher(lista, ...pagamentos.map((p, idx) => h('div', { class: 'pagamento' },
      h('span', {}, rotuloForma(p.forma)),
      h('strong', {}, moeda(p.valor)),
      h('button', { class: 'btn-icone', 'aria-label': 'Remover', onclick: () => { pagamentos.splice(idx, 1); atualizar(); } }, '✕'))));
    if (preencherValor) valor.value = k.falta > 0 ? valorParaCampo(k.falta) : '';
    // Dinheiro em 1 clique: o valor exato ou a nota que o cliente entregou (o troco aparece na hora).
    encher(rapidos, k.falta > 0 && !k.erro ? [
      h('button', { class: 'btn', onclick: () => receber('Dinheiro', k.falta) }, `💵 Exato ${moeda(k.falta)}`),
      notasProvaveis(k.falta).map(n => h('button', { class: 'btn', onclick: () => receber('Dinheiro', n) }, `💵 ${moeda(n)}`)),
    ] : null);
    confirmar.textContent = modo === 'itens'
      ? (selecionados.size === emAberto.length && emAberto.every(i => unidades(i) === i.quantidade) ? 'Receber e fechar a conta' : 'Receber itens marcados')
      : pendentes ? 'Confirmar e enviar para a cozinha' : 'Confirmar fechamento';
    confirmar.disabled = !!k.erro || centavos(k.falta) > 0;
  };

  const trocarModo = m => {
    if (modo === m) return;
    modo = m;
    pagamentos.length = 0;
    atualizar();
  };

  const receber = (forma, v) => {
    pagamentos.push({ forma, valor: v });
    atualizar();
    if (temTeclado()) { valor.focus(); valor.select(); }
  };

  const adicionar = async forma => {
    const v = lerValor(valor.value);
    if (!(v > 0)) { toast('Informe o valor recebido.', 'aviso'); valor.focus(); return; }
    // Pix configurado: mostra o QR Code com o valor; só entra no pagamento quando o caixa confirmar.
    if (forma === 'Pix' && painel.pixAtivo) {
      if (centavos(v) > centavos(calcular().falta)) { toast(`O Pix não pode passar do que falta (${moeda(calcular().falta)}).`, 'aviso'); return; }
      const k = calcular();
      const conta = { ...(modo === 'itens' ? escolha() : { itemIds: null }), taxaServico: k.taxa, desconto: k.desc };
      if (!await mostrarPix(v, c.id, { imprimir: true, conta })) return;
      // A conta já saiu impressa junto com o QR: no fim não imprime de novo.
      pagamentos.push({ forma, valor: v, contaImpressa: true });
      atualizar();
      return;
    }
    receber(forma, v);
  };

  const imprimirDivisao = botao => ocupado(botao, async () => {
    const r = await tentar(() => api.post(`/comandas/${c.id}/preconta?pessoas=${pessoas}`));
    if (r) avisarImpressao(r.impressao);
  });

  const concluir = () => ocupado(confirmar, async () => {
    const k = calcular();
    const corpo = {
      desconto: k.desc, taxaServico: k.taxa,
      pagamentos: pagamentos.map(p => ({ forma: p.forma, valor: p.valor })),
      imprimir: !pagamentos.some(p => p.contaImpressa),
      enviarPendentes: modo === 'conta' && pendentes > 0,
    };
    if (modo === 'conta') {
      const r = await tentar(() => api.post(`/comandas/${c.id}/fechar`, corpo));
      if (!r) return;
      if (r.impressaoCozinha) avisarImpressao({ ...r.impressaoCozinha, mensagem: `Pedido na cozinha (PAGO): ${r.impressaoCozinha.mensagem}` });
      avisarImpressao(r.impressao);
      toast(r.comanda.troco > 0 ? `Conta fechada. TROCO: ${moeda(r.comanda.troco)}` : 'Conta fechada.', 'ok', 8000);
      location.hash = '#/';
      return;
    }
    const r = await tentar(() => api.post(`/comandas/${c.id}/receber-itens`, { ...corpo, ...escolha() }));
    if (!r) return;
    avisarImpressao(r.impressao);
    const troco = r.recebimento.troco > 0 ? ` TROCO: ${moeda(r.recebimento.troco)}` : '';
    if (r.comanda.status === 'Fechada') {
      toast(`Último pagamento recebido: conta fechada.${troco}`, 'ok', 8000);
      location.hash = '#/';
    } else {
      toast(`Pagamento parcial recebido. Falta ${moeda(r.comanda.restante)}.${troco}`, 'ok', 8000);
      render(app, id);
    }
  });

  // Computador do balcão: digita o valor, D/P/C lança a forma, Enter confirma.
  aoSair();
  teclas = e => {
    if (!app.isConnected) return aoSair();
    if (e.ctrlKey || e.altKey || e.metaKey || document.querySelector('.janela-fundo')) return;
    const forma = FORMAS.find(f => f.tecla === e.key.toUpperCase());
    if (forma && e.target !== desconto) { e.preventDefault(); adicionar(forma.id); return; }
    if (e.key === 'Enter' && e.target.tagName !== 'BUTTON' && !confirmar.disabled) { e.preventDefault(); concluir(); }
  };
  document.addEventListener('keydown', teclas);

  chkTaxa.addEventListener('change', () => atualizar());
  desconto.addEventListener('input', () => atualizar());

  encher(app,
    h('div', { class: 'cabecalho' }, h('a', { href: `#/comanda/${c.id}`, class: 'voltar' }, '← Voltar à comanda')),
    h('h1', {}, `Fechar conta · ${c.identificacao}`),
    h('div', { class: 'fechamento' },
      h('section', { class: 'painel-bloco' },
        h('h2', {}, 'Conta'),
        h('div', { class: 'segmentos' }, botoesModo.conta, botoesModo.itens),
        h('small', { class: 'sutil' }, 'Por itens: marque o que uma pessoa consumiu e receba só isso. A comanda continua aberta para o resto.'),
        blocoItens,
        pct > 0 && temAqui ? h('label', { class: 'check' }, chkTaxa, `Cobrar taxa de serviço (${pct}%)`,
          temOutros ? h('small', { class: 'sutil' }, '\u00a0· só nos itens para comer aqui') : null) : null,
        pct > 0 && !temAqui ? h('small', { class: 'sutil' }, 'Sem taxa de serviço: pedido para levar/retirada.') : null,
        campo('Desconto (R$)', desconto),
        resumo,
        blocoDivisao),
      h('section', { class: 'painel-bloco' },
        h('h2', {}, 'Pagamento'),
        campo('Valor recebido', valor, 'Digite o valor e toque na forma de pagamento. Pode combinar várias.'),
        h('div', { class: 'formas' }, FORMAS.map(f => h('button', { class: 'btn grande', onclick: () => adicionar(f.id) }, f.rotulo))),
        rapidos,
        temTeclado() ? h('div', { class: 'atalhos' }, 'Atalhos: ', FORMAS.map(f => [h('kbd', {}, f.tecla), ` ${f.id === 'Cartao' ? 'Cartão' : f.id}  `]), h('kbd', {}, 'Enter'), ' confirma') : null,
        lista,
        confirmar)));
  atualizar();
  if (temTeclado()) { valor.focus(); valor.select(); }
}
