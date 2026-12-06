// Tela do cliente na mesa (QR Code): ver cardápio, montar o pedido, acompanhar a conta e chamar o garçom.
import { api, ErroApi } from './api.js';
import { h, moeda, toast, encher } from './ui.js';
import { chipsIngredientes, contarIds, idsTirados, descontoTotal, textoRetirada, listaAdicionais, idsRepetidos, textoAdicional } from './ingredientes.js';

const [, mesa, token] = location.pathname.match(/^\/m\/(\d+)\/([0-9a-fA-F]+)/) ?? [];
const base = `/publico/mesas/${mesa}/${token}`;
const CHAVE_CARRINHO = `tiudri-carrinho-${mesa}-${token}`;
const CHAVE_NOME = 'tiudri-nome';

const app = document.getElementById('app');
const barra = document.getElementById('carrinho-barra');
let dados = null;
let aba = 'cardapio';
let categoriaAtiva = null;
let carrinho = lerCarrinho();

function lerCarrinho() {
  try { return JSON.parse(localStorage.getItem(CHAVE_CARRINHO)) ?? []; } catch { return []; }
}
const salvarCarrinho = () => localStorage.setItem(CHAVE_CARRINHO, JSON.stringify(carrinho));
const produtoPorId = id => dados.cardapio.flatMap(c => c.produtos.map(p => ({ ...p, bebida: c.bebida }))).find(p => p.id === id);

/** Preço da linha do carrinho com os adicionais escolhidos (o atendente confere trocas). */
function precoLinha(l) {
  const p = produtoPorId(l.produtoId);
  if (!p) return 0;
  const n = contarIds(l.adicionalIds);
  const adic = p.adicionais.reduce((s, a) => s + a.preco * (n.get(a.id) ?? 0), 0);
  return (p.preco - descontoTotal(p.ingredientes, contarIds(l.semIngredienteIds), p.preco) + adic) * l.quantidade;
}

function telaErro(msg) {
  document.getElementById('abas').hidden = true;
  barra.replaceChildren();
  encher(app, h('div', { class: 'cli-erro' }, h('div', { class: 'cli-erro-icone' }, '📵'), h('h1', {}, 'Ops!'), h('p', {}, msg)));
}

async function carregar() {
  try {
    dados = await api.get(base);
  } catch (e) {
    telaErro(e instanceof ErroApi && e.status === 404
      ? 'Este QR Code não está funcionando. Chame um atendente para fazer seu pedido.'
      : e.message);
    return false;
  }
  document.getElementById('loja').textContent = dados.nomeLoja;
  document.getElementById('slogan').textContent = dados.slogan ?? '';
  document.getElementById('mesa').replaceChildren(h('small', {}, 'MESA'), String(dados.mesa));
  document.getElementById('abas').hidden = false;
  document.getElementById('total-aba').textContent = dados.conta.itens.length ? `· ${moeda(dados.conta.restante)}` : '';
  // Remove do carrinho o que saiu do cardápio.
  carrinho = carrinho.filter(l => produtoPorId(l.produtoId));
  return true;
}

function desenhar() {
  document.querySelectorAll('#abas button').forEach(b => b.classList.toggle('ativo', b.dataset.aba === aba));
  if (aba === 'cardapio') desenharCardapio(); else desenharConta();
  desenharBarra();
}

function desenharCardapio() {
  const cats = dados.cardapio.filter(c => c.produtos.length);
  if (!cats.length) { encher(app, h('p', { class: 'vazio' }, 'Cardápio indisponível no momento.')); return; }
  const chips = h('div', { class: 'cli-chips' }, cats.map(c => h('button', {
    class: 'cli-chip' + (categoriaAtiva === c.id ? ' ativo' : ''),
    onclick: () => { categoriaAtiva = c.id; document.getElementById(`cat-${c.id}`)?.scrollIntoView({ behavior: 'smooth', block: 'start' }); desenharChips(); },
  }, c.nome)));
  const desenharChips = () => chips.querySelectorAll('.cli-chip').forEach((b, i) => b.classList.toggle('ativo', cats[i].id === categoriaAtiva));

  encher(app, chips, cats.map(c => h('section', { class: 'cli-categoria', id: `cat-${c.id}` },
    h('h2', {}, c.nome),
    c.produtos.map(p => h('button', { class: 'cli-produto', onclick: () => abrirProduto({ ...p, bebida: c.bebida }) },
      h('div', { class: 'cli-produto-info' },
        h('strong', {}, p.nome),
        p.descricao ? h('small', {}, p.descricao) : null,
        p.ingredientes.length && !p.descricao ? h('small', {}, p.ingredientes.map(i => (i.quantidade > 1 ? `${i.quantidade}× ` : '') + i.nome).join(', ')) : null,
        h('span', { class: 'cli-preco' }, moeda(p.preco))),
      h('span', { class: 'cli-mais', 'aria-hidden': 'true' }, '+'))))));
}

/** Folha que sobe de baixo para escolher quantidade, tirar ingredientes, adicionais e observação. */
function folha(conteudo, rodape) {
  const fundo = h('div', { class: 'cli-folha-fundo' });
  const fechar = () => { fundo.remove(); document.body.classList.remove('travado'); };
  fundo.addEventListener('click', e => { if (e.target === fundo) fechar(); });
  fundo.append(h('div', { class: 'cli-folha', role: 'dialog', 'aria-modal': 'true' },
    h('button', { class: 'cli-folha-fechar', 'aria-label': 'Fechar', onclick: fechar }, '✕'),
    h('div', { class: 'cli-folha-corpo' }, conteudo),
    h('div', { class: 'cli-folha-rodape' }, rodape)));
  document.body.append(fundo);
  document.body.classList.add('travado');
  return fechar;
}

function abrirProduto(p, linhaExistente = null, indice = -1) {
  let qtd = linhaExistente?.quantidade ?? 1;
  // Só os ingredientes que ainda existem no produto (o cardápio pode ter mudado desde que foi pro carrinho).
  const sem = new Map([...contarIds(linhaExistente?.semIngredienteIds)]
    .filter(([id, n]) => p.ingredientes.some(i => i.id === id && n <= (i.quantidade ?? 1))));
  // Adicionais: id → quantidade (2 ovos), só os que ainda existem no produto.
  const com = new Map([...contarIds(linhaExistente?.adicionalIds)].filter(([id]) => p.adicionais.some(a => a.id === id)));
  let agora = linhaExistente?.entregarAgora ?? true;
  // Um lanche para levar para casa, embalado.
  const levar = h('input', { type: 'checkbox', checked: linhaExistente?.consumo === 'Levar' });
  const obs = h('textarea', { rows: 2, maxlength: 200, placeholder: 'Ex.: bem passado, sem sal…' });
  obs.value = linhaExistente?.observacao ?? '';
  const qtdEl = h('span', { class: 'qtd' });
  const botao = h('button', { class: 'btn primario grande cli-adicionar' });

  const atualizar = () => {
    qtdEl.textContent = qtd;
    const adic = p.adicionais.reduce((s, a) => s + a.preco * (com.get(a.id) ?? 0), 0);
    const desconto = descontoTotal(p.ingredientes, sem, p.preco);
    botao.textContent = `${linhaExistente ? 'Salvar' : 'Adicionar'} · ${moeda((p.preco - desconto + adic) * qtd)}`;
  };

  const fechar = folha([
    h('h2', { class: 'cli-folha-titulo' }, p.nome),
    p.descricao ? h('p', { class: 'sutil' }, p.descricao) : null,
    h('p', { class: 'cli-preco grande' }, moeda(p.preco)),
    p.ingredientes.length ? h('fieldset', {},
      h('legend', {}, 'Ingredientes · toque no que não quer'),
      chipsIngredientes(p.ingredientes, sem, atualizar)) : null,
    p.adicionais.length ? h('fieldset', {},
      h('legend', {}, 'Adicionais'),
      listaAdicionais(p.adicionais, com, atualizar)) : null,
    p.bebida ? h('fieldset', {},
      h('legend', {}, 'Quando trazer?'),
      (() => {
        const b1 = h('button', { class: 'segmento', onclick: () => { agora = true; seg(); } }, '🥤 Agora');
        const b2 = h('button', { class: 'segmento', onclick: () => { agora = false; seg(); } }, '🍔 Junto com o lanche');
        const seg = () => { b1.classList.toggle('ativo', agora); b2.classList.toggle('ativo', !agora); };
        seg();
        return h('div', { class: 'segmentos' }, b1, b2);
      })()) : null,
    h('label', { class: 'campo' }, h('span', {}, 'Observação'), obs),
    p.bebida ? null : h('label', { class: 'check' }, levar, '🥡 Para levar (embalado)'),
    p.ingredientes.length && p.adicionais.length
      ? h('small', { class: 'sutil' }, 'Trocou um ingrediente por um adicional? O atendente confere o valor.') : null,
  ], [
    h('div', { class: 'stepper' },
      h('button', { class: 'btn', 'aria-label': 'Menos', onclick: () => { if (qtd > 1) { qtd--; atualizar(); } } }, '−'),
      qtdEl,
      h('button', { class: 'btn', 'aria-label': 'Mais', onclick: () => { if (qtd < 10) { qtd++; atualizar(); } } }, '+')),
    botao,
  ]);

  botao.addEventListener('click', () => {
    const linha = {
      produtoId: p.id, quantidade: qtd, observacao: obs.value.trim() || null,
      semIngredienteIds: idsTirados(sem), adicionalIds: idsRepetidos(com), entregarAgora: p.bebida ? agora : null,
      consumo: !p.bebida && levar.checked ? 'Levar' : null,
    };
    if (indice >= 0) carrinho[indice] = linha; else carrinho.push(linha);
    salvarCarrinho();
    fechar();
    if (indice >= 0) abrirCarrinho(); else toast(`${p.nome} no seu pedido.`);
    desenharBarra();
  });
  atualizar();
}

function desenharBarra() {
  const qtd = carrinho.reduce((s, l) => s + l.quantidade, 0);
  if (!qtd || aba !== 'cardapio') { barra.replaceChildren(); return; }
  encher(barra, h('button', { class: 'cli-barra', onclick: abrirCarrinho },
    h('span', { class: 'cli-barra-qtd' }, qtd),
    h('span', {}, 'Ver meu pedido'),
    h('strong', {}, moeda(carrinho.reduce((s, l) => s + precoLinha(l), 0)))));
}

function descricaoLinha(l, p) {
  return [
    ...p.ingredientes.filter(i => l.semIngredienteIds.includes(i.id))
      .map(i => 'sem ' + textoRetirada(i.nome, contarIds(l.semIngredienteIds).get(i.id), i.quantidade ?? 1)),
    ...p.adicionais.filter(a => l.adicionalIds.includes(a.id))
      .map(a => 'com ' + textoAdicional(a.nome, contarIds(l.adicionalIds).get(a.id))),
    l.entregarAgora === true ? 'trazer agora' : l.entregarAgora === false ? 'junto com o lanche' : null,
    l.consumo === 'Levar' ? 'para levar' : null,
    l.observacao,
  ].filter(Boolean).join(' · ');
}

function abrirCarrinho() {
  const nome = h('input', { type: 'text', maxlength: 40, placeholder: 'Seu nome (opcional)', autocomplete: 'given-name' });
  nome.value = localStorage.getItem(CHAVE_NOME) ?? '';
  const enviar = h('button', { class: 'btn sucesso grande cli-adicionar' }, `Enviar pedido · ${moeda(carrinho.reduce((s, l) => s + precoLinha(l), 0))}`);

  const fechar = folha([
    h('h2', { class: 'cli-folha-titulo' }, 'Seu pedido'),
    carrinho.map((l, i) => {
      const p = produtoPorId(l.produtoId);
      const desc = descricaoLinha(l, p);
      return h('div', { class: 'cli-linha' },
        h('button', { class: 'cli-linha-info', onclick: () => { fechar(); abrirProduto(p, l, i); } },
          h('strong', {}, `${l.quantidade}x ${p.nome}`),
          desc ? h('small', {}, desc) : null,
          h('small', { class: 'cli-editar' }, 'Toque para alterar')),
        h('span', {}, moeda(precoLinha(l))),
        h('button', { class: 'btn-icone', 'aria-label': `Tirar ${p.nome}`, onclick: () => {
          carrinho.splice(i, 1); salvarCarrinho(); fechar(); desenharBarra(); if (carrinho.length) abrirCarrinho();
        } }, '✕'));
    }),
    h('label', { class: 'campo' }, h('span', {}, 'Nome para o pedido'), nome),
    h('p', { class: 'sutil' }, 'O atendente confere seu pedido antes de ir para a cozinha.'),
  ], [enviar]);

  enviar.addEventListener('click', async () => {
    enviar.disabled = true;
    try {
      localStorage.setItem(CHAVE_NOME, nome.value.trim());
      const conta = await api.post(`${base}/pedido`, { nome: nome.value.trim() || null, itens: carrinho });
      carrinho = [];
      salvarCarrinho();
      dados.conta = conta;
      fechar();
      aba = 'conta';
      await atualizarDados();
      toast('Pedido enviado! Aguarde a confirmação do atendente.', 'ok', 6000);
    } catch (e) {
      toast(e.message, 'erro', 6000);
      enviar.disabled = false;
    }
  });
}

const SITUACAO = { 'Aguardando confirmação': 'aguardando', Confirmado: 'confirmado', Pago: 'pago' };

function desenharConta() {
  const c = dados.conta;
  const chamou = tipo => dados.chamados.includes(tipo);
  const chamar = async (tipo, botao) => {
    botao.disabled = true;
    try {
      await api.post(`${base}/chamar`, { tipo });
      toast(tipo === 'Conta' ? 'Pedimos a conta para você. Já vamos até a mesa!' : 'O garçom foi chamado!', 'ok', 5000);
      await atualizarDados();
    } catch (e) { toast(e.message, 'erro', 6000); botao.disabled = false; }
  };
  const botaoChamar = (tipo, rotulo, feito) => h('button', {
    class: 'btn grande ' + (chamou(tipo) ? 'cli-chamado' : tipo === 'Conta' ? 'primario' : ''),
    disabled: chamou(tipo), onclick: e => chamar(tipo, e.currentTarget),
  }, chamou(tipo) ? feito : rotulo);

  encher(app,
    h('div', { class: 'cli-chamar' },
      botaoChamar('Garcom', '🙋 Chamar garçom', '✓ Garçom chamado'),
      botaoChamar('Conta', '🧾 Pedir a conta', '✓ Conta pedida')),
    h('h2', {}, `Mesa ${dados.mesa}`),
    c.itens.length
      ? h('div', { class: 'cli-conta' },
        c.itens.map(i => h('div', { class: 'cli-conta-item' },
          h('div', {},
            h('strong', {}, `${i.quantidade}x ${i.nome}`),
            i.detalhes.length ? h('small', {}, i.detalhes.join(' · ')) : null,
            h('span', { class: `cli-situacao ${SITUACAO[i.situacao] ?? ''}` }, i.situacao)),
          h('span', {}, moeda(i.total)))),
        h('div', { class: 'totais' },
          h('div', { class: 'linha total' }, h('span', {}, 'Total'), h('span', {}, moeda(c.total))),
          c.jaPago > 0 ? h('div', { class: 'linha' }, h('span', {}, 'Já pago'), h('span', {}, '-' + moeda(c.jaPago))) : null,
          c.jaPago > 0 ? h('div', { class: 'linha falta' }, h('span', {}, 'Falta pagar'), h('span', {}, moeda(c.restante))) : null),
        h('p', { class: 'sutil' }, 'O pagamento é feito no caixa ou com o garçom.'))
      : h('p', { class: 'vazio' }, 'Nenhum pedido ainda. Escolha no cardápio!'),
    h('button', { class: 'btn grande cli-voltar', onclick: () => { aba = 'cardapio'; desenhar(); } }, '📖 Ver cardápio'));
}

async function atualizarDados() {
  if (await carregar()) desenhar();
}

document.querySelectorAll('#abas button').forEach(b => b.addEventListener('click', () => {
  aba = b.dataset.aba;
  window.scrollTo(0, 0);
  desenhar();
}));

// A conta muda quando o atendente confirma: atualiza sozinho enquanto a tela está aberta.
setInterval(() => {
  if (document.visibilityState === 'visible' && aba === 'conta' && !document.querySelector('.cli-folha-fundo')) atualizarDados();
}, 15000);
document.addEventListener('visibilitychange', () => {
  if (document.visibilityState === 'visible' && !document.querySelector('.cli-folha-fundo')) atualizarDados();
});

if (!mesa) telaErro('Endereço inválido. Use o QR Code da mesa.');
else await atualizarDados();
