import { api, tentar } from './api.js';
import { h, moeda, janela, toast, avisarImpressao, ocupado } from './ui.js';

/**
 * Mostra o QR Code do Pix com o valor para o cliente escanear.
 * Com `imprimir` (e a comanda), sai impresso um cupom com a conta e o QR juntos, na impressora do comprovante.
 * `conta` = { itemIds (nulo = conta inteira), taxaServico, desconto }, como na tela de fechamento.
 * Com `confirmar`, devolve true quando o caixa toca em "Pix recebido" (false se voltar).
 */
export async function mostrarPix(valor, comandaId, { confirmar = true, imprimir = false, conta = {} } = {}) {
  const v = Math.round(valor * 100) / 100;
  const imprimirCupom = () => tentar(() => api.post(`/comandas/${comandaId}/pix`, { valor: v, ...conta }));
  let r;
  if (imprimir && comandaId) {
    const resp = await imprimirCupom();
    if (!resp) return false;
    avisarImpressao(resp.impressao);
    r = resp.cobranca;
  } else {
    const q = new URLSearchParams({ valor: String(v) });
    if (comandaId) q.set('comanda', comandaId);
    r = await tentar(() => api.get(`/pix?${q}`));
  }
  if (!r) return false;
  return new Promise(resolve => {
    let pago = false;
    const qr = h('div', { class: 'pix-qr' });
    qr.innerHTML = r.svg;
    const copiar = () => navigator.clipboard?.writeText(r.copiaECola)
      .then(() => toast('Código Pix copiado. Pode colar no WhatsApp do cliente.'), () => toast('Não deu para copiar neste navegador.', 'aviso'));
    const acoes = [h('button', { class: 'btn', onclick: () => j.fechar() }, confirmar ? 'Voltar' : 'Fechar')];
    if (confirmar) acoes.push(h('button', { class: 'btn sucesso', onclick: () => { pago = true; j.fechar(); } }, '✓ Pix recebido'));
    const reimprimir = h('button', { class: 'btn pequeno', onclick: () => ocupado(reimprimir, async () => {
      const x = await imprimirCupom();
      if (x) avisarImpressao(x.impressao);
    }) }, '🖨 Imprimir de novo');
    const j = janela('Pagar com Pix', h('div', { class: 'pix' },
      imprimir && comandaId ? h('div', { class: 'pix-aguardando' }, '🖨 Conta e QR Code impressos. Aguardando o pagamento…') : null,
      h('div', { class: 'pix-valor' }, moeda(r.valor)),
      qr,
      h('p', { class: 'sutil' }, 'Cliente: abra o app do banco, Pix → Ler QR Code. O valor já vem preenchido.'),
      h('p', { class: 'pix-recebedor' }, r.nome, h('br'), h('small', { class: 'sutil' }, `Chave: ${r.chaveParaExibir}`)),
      h('div', { class: 'acoes-linha pix-botoes' },
        imprimir && comandaId ? reimprimir : null,
        h('button', { class: 'btn pequeno', onclick: copiar }, '📋 Copiar código Pix (copia e cola)')),
      confirmar ? h('p', { class: 'aviso' }, 'Confira no app do banco se o Pix caiu antes de tocar em "Pix recebido".') : null),
      acoes, { aoFechar: () => resolve(pago) });
  });
}
