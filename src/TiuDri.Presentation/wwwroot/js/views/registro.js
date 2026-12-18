// Entrada num aparelho: escolhe o nome na lista de pessoas cadastradas.
// Caixa e gerente: PIN de 4 números (também no computador do caixa). Equipe: espera o caixa aprovar;
// no computador do caixa, entra direto (só a tela de pedidos).
import { api, tentar } from '../api.js';
import { h, ocupado, encher } from '../ui.js';

let raiz, aoEntrar;

const moldura = (...filhos) => h('div', { class: 'registro' },
  h('img', { class: 'logo', src: 'img/logo.webp', alt: 'Tiu Dri Lanches - Irmão bem ti vi', width: 220, height: 220 }),
  ...filhos);

export async function render(app, entrou) {
  raiz = app; aoEntrar = entrou;
  // O aparelho já pediu acesso e está esperando (recarregou a página, por exemplo)?
  const s = await tentar(() => api.get('/acesso/situacao'));
  if (s?.situacao === 'Pendente') return aguardar(s.nome);
  await escolherNome(s?.situacao === 'Recusado' ? 'O acesso deste aparelho foi recusado. Fale com o caixa.'
    : s?.situacao === 'Expirado' ? 'O pedido de acesso expirou. Peça de novo.' : null);
}

async function entrou() {
  const u = await tentar(() => api.get('/eu'));
  if (u) aoEntrar(u);
}

async function escolherNome(aviso = null) {
  const info = await tentar(() => api.get('/acesso'));
  if (!info) { encher(raiz, moldura(h('p', {}, 'Sem conexão com o sistema.'))); return; }
  const { local, pessoas, precisaPrimeiroGerente } = info;
  if (precisaPrimeiroGerente) return primeiroGerente();

  const botoes = pessoas.map(p => h('button', {
    class: 'btn nome-pessoa',
    onclick: e => p.temPin ? pedirPin(p) : local ? entrarDireto(e.currentTarget, p) : pedirAprovacao(e.currentTarget, p),
  }, p.nome, p.temPin ? h('span', { class: 'cadeado', 'aria-hidden': 'true' }, ' 🔒') : null));

  encher(raiz, moldura(
    h('h1', {}, 'Quem é você?'),
    aviso ? h('p', { class: 'aviso-registro' }, aviso) : null,
    pessoas.length
      ? h('div', { class: 'lista-nomes' }, botoes)
      : h('p', {}, 'Nenhuma pessoa cadastrada. Peça ao gerente para cadastrar você.'),
    h('small', {}, local
      ? 'Gerente e caixa (🔒) entram com o PIN. Para cadastrar alguém, entre como gerente: Config. → Pessoas.'
      : 'Não achou seu nome? Peça ao gerente para cadastrar você. Cliente? Use o QR Code da sua mesa.')));
}

/** Primeira instalação: no computador do caixa, cadastra o gerente (com PIN) que vai cuidar do sistema. */
function primeiroGerente() {
  const nome = h('input', { type: 'text', placeholder: 'Nome do gerente', maxlength: 40, autocomplete: 'off' });
  const pinAttrs = { type: 'password', inputmode: 'numeric', pattern: '[0-9]*', maxlength: 4, autocomplete: 'new-password', class: 'campo-pin' };
  const pin = h('input', { ...pinAttrs, placeholder: 'PIN', 'aria-label': 'PIN de 4 números' });
  const pin2 = h('input', { ...pinAttrs, placeholder: 'Repita', 'aria-label': 'Repita o PIN' });
  [pin, pin2].forEach(c => c.addEventListener('input', () => { c.value = c.value.replace(/\D/g, ''); }));
  const erro = h('p', { class: 'aviso-registro', hidden: true });
  const falhar = (msg, campo) => { erro.textContent = msg; erro.hidden = false; campo.focus(); };
  const ir = () => ocupado(botao, async () => {
    if (!nome.value.trim()) return falhar('Informe o nome do gerente.', nome);
    if (!/^\d{4}$/.test(pin.value)) return falhar('O PIN deve ter 4 números.', pin);
    if (pin.value !== pin2.value) return falhar('Os dois PINs não são iguais.', pin2);
    try {
      const r = await api.post('/acesso/primeiro-gerente', { nome: nome.value, nivel: 'Gerente', pin: pin.value });
      if (r.situacao === 'Aprovado') entrou();
    } catch (e) { falhar(e.message, nome); }
  });
  const botao = h('button', { class: 'btn primario grande', onclick: ir }, 'Cadastrar e entrar');
  pin2.addEventListener('keydown', e => { if (e.key === 'Enter') ir(); });
  encher(raiz, moldura(
    h('h1', {}, 'Primeiro acesso'),
    h('p', {}, 'Cadastre o gerente. Ele entra com o PIN e cadastra o resto da equipe em Config. → Pessoas.'),
    nome, h('div', { class: 'pins' }, pin, pin2), erro, botao,
    h('small', {}, 'Guarde o PIN: sem ele, este computador fica só com a tela de pedidos.')));
  nome.focus();
}

async function entrarDireto(botao, p) {
  const r = await ocupado(botao, () => tentar(() => api.post('/acesso/entrar', { pessoaId: p.id })));
  if (r?.situacao === 'Aprovado') entrou();
}

function pedirPin(p) {
  const pin = h('input', { type: 'password', inputmode: 'numeric', pattern: '[0-9]*', maxlength: 4, placeholder: '• • • •',
    autocomplete: 'off', class: 'campo-pin', 'aria-label': 'PIN de 4 números' });
  const erro = h('p', { class: 'aviso-registro', hidden: true });
  const ir = async () => {
    if (!/^\d{4}$/.test(pin.value)) { pin.focus(); return; }
    await ocupado(botao, async () => {
      try {
        const r = await api.post('/acesso/entrar', { pessoaId: p.id, pin: pin.value });
        if (r.situacao === 'Aprovado') entrou();
      } catch (e) {
        erro.textContent = e.message; erro.hidden = false;
        pin.value = ''; pin.focus();
      }
    });
  };
  const botao = h('button', { class: 'btn primario grande', onclick: ir }, 'Entrar');
  pin.addEventListener('input', () => { pin.value = pin.value.replace(/\D/g, ''); if (pin.value.length === 4) ir(); });
  encher(raiz, moldura(
    h('h1', {}, p.nome),
    h('p', {}, 'Digite o seu PIN de 4 números.'),
    pin, erro, botao,
    h('button', { class: 'btn-link', onclick: e => pedirAprovacao(e.currentTarget, p) }, 'Esqueci o PIN: pedir aprovação ao caixa'),
    h('button', { class: 'btn-link', onclick: () => escolherNome() }, '← Não sou eu')));
  pin.focus();
}

async function pedirAprovacao(botao, p) {
  const r = await ocupado(botao, () => tentar(() => api.post('/acesso/entrar', { pessoaId: p.id })));
  if (r?.situacao === 'Pendente') aguardar(r.nome);
  else if (r?.situacao === 'Aprovado') entrou();
}

/** Espera o caixa (ou um gerente) aprovar. Pergunta ao servidor a cada poucos segundos. */
function aguardar(nome) {
  const tela = moldura(
    h('h1', {}, 'Aguardando aprovação'),
    h('div', { class: 'girando', 'aria-hidden': 'true' }),
    h('p', {}, `Olá, ${nome}! Peça para o caixa ou um gerente aprovar este aparelho.`),
    h('small', {}, 'Esta tela continua sozinha assim que aprovarem.'),
    h('button', { class: 'btn-link', onclick: async () => { await tentar(() => api.post('/acesso/sair')); escolherNome(); } },
      'Cancelar e escolher outro nome'));
  encher(raiz, tela);
  const verificar = async () => {
    if (!tela.isConnected) return;
    const s = await tentar(() => api.get('/acesso/situacao'));
    if (!tela.isConnected) return;
    if (s?.situacao === 'Aprovado') return entrou();
    if (s?.situacao === 'Recusado') return escolherNome('O caixa recusou o acesso deste aparelho.');
    if (s?.situacao === 'Expirado' || s?.situacao === 'Nenhum') return escolherNome('O pedido expirou sem resposta. Peça de novo.');
    setTimeout(verificar, 3000);
  };
  setTimeout(verificar, 3000);
}
