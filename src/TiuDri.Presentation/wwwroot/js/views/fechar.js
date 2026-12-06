import { api, tentar } from '../api.js';
import { h, moeda, lerValor, valorParaCampo, campo, toast, avisarImpressao, ocupado, encher } from '../ui.js';

const FORMAS = [
  { id: 'Dinheiro', rotulo: '💵 Dinheiro' },
  { id: 'Pix', rotulo: '⚡ Pix' },
  { id: 'Cartao', rotulo: '💳 Cartão' },
];
const rotuloForma = id => FORMAS.find(f => f.id === id)?.rotulo ?? id;
const centavos = v => Math.round(v * 100);

export async function render(app, id) {
  const [c, painel] = await Promise.all([tentar(() => api.get(`/comandas/${id}`)), tentar(() => api.get('/painel'))]);
  if (!c || !painel) return;
  if (c.status !== 'Aberta') { location.hash = `#/comanda/${id}`; return; }

  const pagamentos = [];
  const pct = painel.taxaServicoPercentual;
  const chkTaxa = h('input', { type: 'checkbox' });
  const desconto = h('input', { type: 'text', inputmode: 'decimal', placeholder: '0,00' });
  const valor = h('input', { type: 'text', inputmode: 'decimal', class: 'valor-grande' });
  const resumo = h('div', { class: 'totais' });
  const lista = h('div', { class: 'lista-pagamentos' });
  const confirmar = h('button', { class: 'btn sucesso grande', onclick: () => fechar() }, 'Confirmar fechamento');

  const calcular = () => {
    const taxa = chkTaxa.checked ? Math.round(c.subtotal * pct) / 100 : 0;
    const desc = lerValor(desconto.value);
    const total = c.subtotal + taxa - (Number.isNaN(desc) ? 0 : desc);
    const pago = pagamentos.reduce((s, p) => s + p.valor, 0);
    const semTroco = pagamentos.filter(p => p.forma !== 'Dinheiro').reduce((s, p) => s + p.valor, 0);
    const falta = Math.max(0, total - pago);
    const troco = Math.max(0, pago - total);
    let erro = null;
    if (Number.isNaN(desc) || desc < 0) erro = 'Desconto inválido.';
    else if (total < 0) erro = 'O desconto é maior que a conta.';
    else if (centavos(semTroco) > centavos(total)) erro = 'Pix/cartão passam do total. Só dinheiro pode gerar troco.';
    return { taxa, desc: Number.isNaN(desc) ? 0 : desc, total, pago, falta, troco, erro };
  };

  const atualizar = (preencherValor = true) => {
    const k = calcular();
    encher(resumo, 
      h('div', { class: 'linha' }, h('span', {}, 'Subtotal'), h('span', {}, moeda(c.subtotal))),
      k.taxa ? h('div', { class: 'linha' }, h('span', {}, `Taxa de serviço (${pct}%)`), h('span', {}, moeda(k.taxa))) : null,
      k.desc ? h('div', { class: 'linha' }, h('span', {}, 'Desconto'), h('span', {}, '-' + moeda(k.desc))) : null,
      h('div', { class: 'linha total' }, h('span', {}, 'Total'), h('span', {}, moeda(k.total))),
      pagamentos.length ? h('div', { class: 'linha' }, h('span', {}, 'Recebido'), h('span', {}, moeda(k.pago))) : null,
      k.falta > 0 ? h('div', { class: 'linha falta' }, h('span', {}, 'Falta'), h('span', {}, moeda(k.falta))) : null,
      k.troco > 0 ? h('div', { class: 'linha troco' }, h('span', {}, 'TROCO'), h('span', {}, moeda(k.troco))) : null,
      k.erro ? h('p', { class: 'aviso' }, k.erro) : null);
    encher(lista, ...pagamentos.map((p, idx) => h('div', { class: 'pagamento' },
      h('span', {}, rotuloForma(p.forma)),
      h('strong', {}, moeda(p.valor)),
      h('button', { class: 'btn-icone', 'aria-label': 'Remover', onclick: () => { pagamentos.splice(idx, 1); atualizar(); } }, '✕'))));
    if (preencherValor) valor.value = k.falta > 0 ? valorParaCampo(k.falta) : '';
    confirmar.disabled = !!k.erro || centavos(k.falta) > 0;
  };

  const adicionar = forma => {
    const v = lerValor(valor.value);
    if (!(v > 0)) { toast('Informe o valor recebido.', 'aviso'); valor.focus(); return; }
    pagamentos.push({ forma, valor: v });
    atualizar();
  };

  const fechar = () => ocupado(confirmar, async () => {
    const k = calcular();
    const r = await tentar(() => api.post(`/comandas/${c.id}/fechar`, {
      desconto: k.desc, taxaServico: k.taxa, pagamentos,
    }));
    if (!r) return;
    avisarImpressao(r.impressao);
    toast(r.comanda.troco > 0 ? `Conta fechada. TROCO: ${moeda(r.comanda.troco)}` : 'Conta fechada.', 'ok', 8000);
    location.hash = '#/';
  });

  chkTaxa.addEventListener('change', () => atualizar());
  desconto.addEventListener('input', () => atualizar());

  encher(app, 
    h('div', { class: 'cabecalho' }, h('a', { href: `#/comanda/${c.id}`, class: 'voltar' }, '← Voltar à comanda')),
    h('h1', {}, `Fechar conta · ${c.identificacao}`),
    h('div', { class: 'fechamento' },
      h('section', { class: 'painel-bloco' },
        h('h2', {}, 'Conta'),
        h('div', { class: 'resumo-itens' }, c.itens.filter(i => i.status !== 'Cancelado').map(i =>
          h('div', { class: 'linha' }, h('span', {}, `${i.quantidade}x ${i.nomeProduto}`), h('span', {}, moeda(i.total))))),
        pct > 0 ? h('label', { class: 'check' }, chkTaxa, `Cobrar taxa de serviço (${pct}%)`) : null,
        campo('Desconto (R$)', desconto),
        resumo),
      h('section', { class: 'painel-bloco' },
        h('h2', {}, 'Pagamento'),
        campo('Valor recebido', valor, 'Digite o valor e toque na forma de pagamento. Pode combinar várias.'),
        h('div', { class: 'formas' }, FORMAS.map(f => h('button', { class: 'btn grande', onclick: () => adicionar(f.id) }, f.rotulo))),
        lista,
        confirmar)));
  atualizar();
}
