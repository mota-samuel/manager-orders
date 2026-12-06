import { api, quandoNaoIdentificado } from './api.js';
import { h, encher } from './ui.js';
import * as painel from './views/painel.js';
import * as comanda from './views/comanda.js';
import * as fechar from './views/fechar.js';
import * as historico from './views/historico.js';
import * as cardapio from './views/cardapio.js';
import * as config from './views/config.js';
import * as registro from './views/registro.js';
import * as qrcodes from './views/qrcodes.js';
import { tocarAviso, toast } from './ui.js';

const rotas = [
  { padrao: /^\/$/, nome: 'painel', view: painel },
  { padrao: /^\/comanda\/(\d+)$/, nome: 'painel', view: comanda },
  // gerente: só o computador do caixa ou aparelho que o caixa liberou (o servidor também bloqueia).
  { padrao: /^\/comanda\/(\d+)\/fechar$/, nome: 'painel', view: fechar, gerente: true },
  { padrao: /^\/historico$/, nome: 'historico', view: historico, gerente: true },
  { padrao: /^\/cardapio$/, nome: 'cardapio', view: cardapio, gerente: true },
  { padrao: /^\/config$/, nome: 'config', view: config, gerente: true },
  { padrao: /^\/qrcodes$/, nome: 'config', view: qrcodes, gerente: true },
];

const app = document.getElementById('app');
let atual = null;     // { view, params }
let usuario = null;

export const usuarioAtual = () => usuario;
export const ehGerente = () => !!usuario?.gerente;

async function navegar() {
  if (!usuario) return;
  const caminho = location.hash.replace(/^#/, '') || '/';
  let rota = rotas.find(r => r.padrao.test(caminho)) || rotas[0];
  if (rota.gerente && !ehGerente()) {
    toast('Esta tela é só para o gerente. Peça para liberar este aparelho no computador do caixa.', 'aviso', 6000);
    history.replaceState(null, '', '#/');
    rota = rotas[0];
  }
  const params = rota === rotas[0] ? [] : (caminho.match(rota.padrao) || []).slice(1);
  document.querySelectorAll('.menu a').forEach(a => a.classList.toggle('ativo', a.dataset.rota === rota.nome));
  // Ao sair de uma tela, ela pode limpar o que ficou pela metade (ex.: comanda aberta sem nenhum item).
  if (atual && (atual.view !== rota.view || atual.params.join() !== params.join())) atual.view.aoSair?.(...atual.params);
  atual = { view: rota.view, params };
  encher(app, h('div', { class: 'carregando-tela' }, 'Carregando…'));
  window.scrollTo(0, 0);
  await rota.view.render(app, ...params);
}

/** Recebe avisos do servidor e atualiza a tela aberta (pedido lançado em outro aparelho, etc.). */
function ouvirEventos() {
  let fonte;
  const conectar = () => {
    fonte = new EventSource('/api/eventos');
    fonte.onmessage = e => {
      const { evento } = JSON.parse(e.data);
      // Cliente pediu ou chamou pelo celular: toca em qualquer tela, para ninguém deixar passar.
      if (evento === 'chamados') {
        tocarAviso();
        navigator.vibrate?.([200, 100, 200]);   // celular do garçom (Android)
        if (atual?.view !== painel) toast('📱 Mesa chamando ou pedido pelo celular. Veja em Pedidos.', 'aviso', 6000);
      }
      atual?.view.aoEvento?.(evento, ...atual.params);
    };
    fonte.onerror = () => { fonte.close(); setTimeout(conectar, 3000); };
  };
  conectar();
}

function mostrarRegistro() {
  usuario = null;
  document.getElementById('topo').hidden = true;
  document.body.classList.add('tela-registro');
  registro.render(app, async u => { await iniciar(u); });
}

async function iniciar(u) {
  usuario = u;
  document.getElementById('usuario').textContent = '👤 ' + u.nome;
  // Garçom vê só "Pedidos"; o menu inteiro é do gerente.
  document.querySelectorAll('.menu a[data-gerente]').forEach(a => { a.hidden = !u.gerente; });
  document.getElementById('topo').hidden = false;
  document.body.classList.remove('tela-registro');
  ouvirEventos();
  await navegar();
}

quandoNaoIdentificado(mostrarRegistro);
window.addEventListener('hashchange', navegar);

try { await iniciar(await api.get('/eu')); }
catch (e) {
  if (e.status !== 401) encher(app, h('div', { class: 'vazio' }, e.message));
}
