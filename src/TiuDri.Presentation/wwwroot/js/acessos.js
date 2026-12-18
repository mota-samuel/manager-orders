// Aviso no topo para quem entrou como caixa ou gerente: "Léo quer entrar neste aparelho" → Aprovar / Recusar.
import { api, tentar } from './api.js';
import { h, encher, hora, tocarAviso, ocupado, toast } from './ui.js';

/** "Android", "iPhone", "Windows"... o suficiente para reconhecer o aparelho. */
function aparelho(ua = '') {
  if (/iPhone/i.test(ua)) return 'iPhone';
  if (/iPad/i.test(ua)) return 'iPad';
  const android = ua.match(/Android[^;)]*;\s*([^;)]+?)(?:\sBuild|\))/i);
  if (android) return android[1].trim() === 'K' ? 'Android' : `Android (${android[1].trim()})`;
  if (/Android/i.test(ua)) return 'Android';
  if (/Windows/i.test(ua)) return 'Windows';
  if (/Mac OS/i.test(ua)) return 'Mac';
  if (/Linux/i.test(ua)) return 'Linux';
  return 'aparelho desconhecido';
}

let conhecidos = new Set();
let revisar;

export async function atualizarPedidosDeAcesso({ tocar = false } = {}) {
  const lista = await tentar(() => api.get('/acessos/pendentes'));
  const area = document.getElementById('pedidos-acesso');
  if (!lista || !area) return;
  // Pedido sem resposta expira em alguns minutos: some do aviso sozinho.
  clearTimeout(revisar);
  if (lista.length) revisar = setTimeout(() => atualizarPedidosDeAcesso(), 60000);
  const novos = lista.filter(p => !conhecidos.has(p.id));
  conhecidos = new Set(lista.map(p => p.id));
  if (tocar && novos.some(p => p.podeAprovar)) { tocarAviso(); navigator.vibrate?.([200, 100, 200]); }

  encher(area, lista.map(p => {
    const responder = (botao, acao) => ocupado(botao, async () => {
      if (await tentar(() => api.post(`/acessos/${p.id}/${acao}`)) === undefined) return;
      toast(acao === 'aprovar' ? `✓ ${p.nome} liberado(a) neste aparelho.` : `Acesso de ${p.nome} recusado.`);
      atualizarPedidosDeAcesso();
    });
    const recusar = h('button', { class: 'btn pequeno', onclick: e => responder(e.currentTarget, 'recusar') }, 'Recusar');
    const aprovar = h('button', { class: 'btn pequeno sucesso', onclick: e => responder(e.currentTarget, 'aprovar') }, 'Aprovar');
    return h('div', { class: 'pedido-acesso' },
      h('div', { class: 'pedido-acesso-texto' },
        h('strong', {}, `🔔 ${p.nome}`), ' quer entrar ',
        p.nivel !== 'Equipe' ? h('span', { class: `etiqueta ${p.nivel.toLowerCase()}` }, p.nivel) : null,
        h('div', { class: 'sutil' }, `${aparelho(p.userAgent)} · pediu às ${hora(p.pedidoEm)}`)),
      p.podeAprovar
        ? h('div', { class: 'acoes-linha' }, recusar, aprovar)
        : h('small', { class: 'sutil' }, p.nivel === 'Gerente'
          ? 'Gerente só é aprovado por um gerente no computador do caixa.' : 'Caixa só é aprovado por um gerente.'));
  }));
}
