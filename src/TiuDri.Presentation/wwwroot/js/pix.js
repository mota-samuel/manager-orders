import { api, tentar } from './api.js';
import { h, moeda, janela, toast } from './ui.js';

/**
 * Mostra o QR Code do Pix com o valor para o cliente escanear.
 * Com `confirmar`, devolve true quando o caixa toca em "Pix recebido" (false se fechar).
 */
export async function mostrarPix(valor, comandaId, { confirmar = true } = {}) {
  const q = new URLSearchParams({ valor: String(Math.round(valor * 100) / 100) });
  if (comandaId) q.set('comanda', comandaId);
  const r = await tentar(() => api.get(`/pix?${q}`));
  if (!r) return false;
  return new Promise(resolve => {
    let pago = false;
    const qr = h('div', { class: 'pix-qr' });
    qr.innerHTML = r.svg;
    const copiar = () => navigator.clipboard?.writeText(r.copiaECola)
      .then(() => toast('Código Pix copiado. Pode colar no WhatsApp do cliente.'), () => toast('Não deu para copiar neste navegador.', 'aviso'));
    const acoes = [h('button', { class: 'btn', onclick: () => j.fechar() }, confirmar ? 'Voltar' : 'Fechar')];
    if (confirmar) acoes.push(h('button', { class: 'btn sucesso', onclick: () => { pago = true; j.fechar(); } }, '✓ Pix recebido'));
    const j = janela('Pagar com Pix', h('div', { class: 'pix' },
      h('div', { class: 'pix-valor' }, moeda(r.valor)),
      qr,
      h('p', { class: 'sutil' }, 'Cliente: abra o app do banco, Pix → Ler QR Code. O valor já vem preenchido.'),
      h('p', { class: 'pix-recebedor' }, r.nome, h('br'), h('small', { class: 'sutil' }, `Chave: ${r.chaveParaExibir}`)),
      h('button', { class: 'btn pequeno', onclick: copiar }, '📋 Copiar código Pix (copia e cola)'),
      confirmar ? h('p', { class: 'aviso' }, 'Confira no app do banco se o Pix caiu antes de tocar em "Pix recebido".') : null),
      acoes, { aoFechar: () => resolve(pago) });
  });
}
