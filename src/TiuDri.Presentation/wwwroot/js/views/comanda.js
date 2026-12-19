import { api, tentar } from '../api.js';
import { chipsIngredientes, idsTirados, descontoTotal, textoRetirada, listaAdicionais, idsRepetidos, textoAdicional } from '../ingredientes.js';
import { ehCaixa } from '../app.js';
import { seletorConsumo, etiquetaConsumo, ROTULO_CONSUMO } from '../consumo.js';
import { previsao, minutos, contarLanches } from '../cozinha.js';
import { h, moeda, hora, dataHora, janela, campo, confirmar, perguntar, toast, avisarImpressao, ocupado, encher, lerValor, valorParaCampo } from '../ui.js';

/** Painel avisa a comanda recém-aberta de uma mesa para já abrir o cardápio (menos toques para o garçom). */
export const CHAVE_ABRIR_CARDAPIO = 'tiudri-abrir-cardapio';

let raiz, comandaId, cardapio = null;
let ultima = null;   // última versão desenhada da comanda

const STATUS_ITEM = { Pendente: 'Não enviado', Enviado: 'Na cozinha', Cancelado: 'Cancelado' };

export async function carregarCardapio(forcar = false) {
  if (!cardapio || forcar) cardapio = await tentar(() => api.get('/cardapio')) || cardapio || [];
  return cardapio;
}

export async function render(app, id) {
  raiz = app;
  comandaId = Number(id);
  await carregarCardapio();
  await desenhar();
  if (sessionStorage.getItem(CHAVE_ABRIR_CARDAPIO) === String(comandaId) && ultima?.id === comandaId) {
    sessionStorage.removeItem(CHAVE_ABRIR_CARDAPIO);
    escolherProduto(ultima);
  }
}

/** Saiu da comanda sem lançar nada (tocou na mesa errada, desistiu): apaga para a mesa não ficar "ocupada com R$ 0,00". */
export function aoSair(id) {
  const c = ultima;
  if (c && c.id === Number(id) && c.status === 'Aberta' && c.itens.length === 0 && c.pagamentos.length === 0)
    api.del(`/comandas/${c.id}`).catch(() => {});
  document.querySelectorAll('.janela-fundo').forEach(j => j.remove());
}

export function aoEvento(evento) {
  if (evento === 'cardapio') carregarCardapio(true);
  if (evento === 'comandas') desenhar();
}

async function desenhar(c) {
  const [dados, cozinha] = await Promise.all([
    c ?? tentar(() => api.get(`/comandas/${comandaId}`)),
    api.get('/cozinha').catch(() => null)]);
  c = dados;
  if (!c || !raiz.isConnected || c.id !== comandaId) return;
  ultima = c;
  const aberta = c.status === 'Aberta';
  const pendentes = c.itens.filter(i => i.status === 'Pendente').length;

  const itens = c.itens.length
    ? c.itens.map(i => linhaItem(c, i, aberta))
    : [h('p', { class: 'vazio' }, 'Nenhum item ainda. Toque em "Adicionar item".')];

  encher(raiz, 
    h('div', { class: 'cabecalho' },
      h('a', { href: '#/', class: 'voltar' }, '← Pedidos'),
      aberta ? h('button', { class: 'btn', onclick: () => editarCabecalho(c) }, 'Mesa / cliente / levar') : null),
    h('div', { class: 'titulo-comanda' },
      h('h1', {}, c.identificacao, etiquetaConsumo(c.consumo)),
      aberta ? h('button', { class: 'btn-nome-cliente' + (c.cliente ? '' : ' vazio'), onclick: () => editarNomeCliente(c) },
        c.cliente ? `👤 ${c.cliente} ✏️` : '＋ Nome do cliente') : null,
      h('p', { class: 'sutil' }, `Comanda #${c.id} · aberta ${dataHora(c.abertaEm)} por ${c.abertaPor}`)),

    c.status === 'Fechada' ? h('div', { class: 'faixa ok' },
      `Fechada ${dataHora(c.fechadaEm)} por ${c.fechadaPor}`,
      c.troco > 0 ? ` · troco ${moeda(c.troco)}` : '') : null,
    c.status === 'Cancelada' ? h('div', { class: 'faixa erro' },
      `Cancelada ${dataHora(c.canceladaEm)} por ${c.canceladaPor}`,
      c.motivoCancelamento ? ` · ${c.motivoCancelamento}` : '') : null,

    h('div', { class: 'itens' }, itens),

    h('div', { class: 'totais' },
      c.taxaServico > 0 ? h('div', { class: 'linha' }, h('span', {}, 'Taxa de serviço'), h('span', {}, moeda(c.taxaServico))) : null,
      c.desconto > 0 ? h('div', { class: 'linha' }, h('span', {}, 'Desconto'), h('span', {}, '-' + moeda(c.desconto))) : null,
      h('div', { class: 'linha total' }, h('span', {}, 'Total'), h('span', {}, moeda(c.total))),
      c.jaRecebido > 0 ? h('div', { class: 'linha' }, h('span', {}, `Já pago (${c.parciais.length} parcial${c.parciais.length > 1 ? 'is' : ''})`), h('span', {}, '-' + moeda(c.jaRecebido))) : null,
      c.jaRecebido > 0 && aberta ? h('div', { class: 'linha falta' }, h('span', {}, 'Falta pagar'), h('span', {}, moeda(c.restante))) : null),

    blocoCozinha(c, cozinha),

    aberta ? h('div', { class: 'barra-acoes' },
      // Fica presa no rodapé do celular: as duas ações do garçom sempre ao alcance do polegar.
      h('div', { class: 'barra-principal' },
        h('button', { class: 'btn primario grande', onclick: () => escolherProduto(c) }, '+ Item'),
        h('button', {
          class: 'btn grande ' + (pendentes ? 'destaque' : ''), disabled: !pendentes,
          onclick: e => enviar(e.currentTarget),
        }, pendentes ? `🖨 Enviar (${pendentes})` : 'Tudo enviado ✓')),
      h('div', { class: 'acoes-secundarias' },
        h('button', { class: 'btn', onclick: e => imprimir(e.currentTarget, 'preconta') }, 'Pré-conta'),
        h('button', { class: 'btn', onclick: e => imprimir(e.currentTarget, 'reimprimir') }, 'Reimprimir pedido'),
        // Pagamento só no caixa: o garçom vê o aviso em vez do botão.
        ehCaixa()
          ? h('button', { class: 'btn sucesso', onclick: () => irFechar() }, '💰 Fechar conta')
          : h('div', { class: 'aviso-caixa' }, '💰 Pagamento no caixa'),
        c.parciais.length ? null : h('button', { class: 'btn perigo-leve', onclick: () => cancelarComanda(c) }, 'Cancelar comanda')))
    : h('div', { class: 'barra-acoes' },
      c.status === 'Fechada' && ehCaixa()
        ? h('button', { class: 'btn', onclick: e => imprimir(e.currentTarget, 'comprovante') }, '🖨 Reimprimir comprovante')
        : null,
      h('a', { class: 'btn', href: '#/' }, 'Voltar aos pedidos')));
}

function detalhesItem(c, i) {
  return [
    // Só quando é diferente da comanda (ex.: na mesa, um lanche para levar).
    i.consumo && i.consumo !== c.consumo ? h('div', { class: 'det consumo' }, ROTULO_CONSUMO[i.consumo].toUpperCase()) : null,
    i.semIngredientes.length ? h('div', { class: 'det sem' }, 'SEM: ' + i.semIngredientes.join(', '),
      i.descontoRetirada > 0 ? h('span', { class: 'det-desconto' }, ` (−${moeda(i.descontoRetirada)}${i.quantidade > 1 ? ' cada' : ''})`) : null) : null,
    i.adicionais.length ? h('div', { class: 'det com' }, 'COM: ' + i.adicionais.map(a => `${textoAdicional(a.nome, a.quantidade)} (+${moeda(a.preco * (a.quantidade ?? 1))})`).join(', ')) : null,
    i.bebida ? h('div', { class: 'det entrega' + (i.entregarAgora ? ' agora' : '') },
      i.entregarAgora ? '🥤 ENTREGAR AGORA' : '🍔 JUNTO COM O LANCHE') : null,
    i.ajusteTroca ? h('div', { class: 'det troca' }, `AJUSTE DA TROCA: ${moeda(i.ajusteTroca)}${i.quantidade > 1 ? ' cada' : ''}`) : null,
    i.observacao ? h('div', { class: 'det obs' }, 'OBS: ' + i.observacao) : null,
  ];
}

function linhaItem(c, i, aberta) {
  const cancelado = i.status === 'Cancelado';
  const pago = i.parcial != null;
  return h('div', { class: `item ${i.status.toLowerCase()}${pago ? ' pago' : ''}` },
    h('div', { class: 'item-principal' },
      h('div', {},
        h('div', { class: 'item-nome' }, `${i.quantidade}x ${i.nomeProduto}`),
        detalhesItem(c, i),
        h('div', { class: 'det sutil' },
          i.prontoEm
            ? h('span', { class: 'etiqueta pronto' }, `Pronto ✓ ${hora(i.prontoEm)}`)
            : h('span', { class: `etiqueta ${i.status.toLowerCase()}` }, STATUS_ITEM[i.status],
                i.status === 'Enviado' && !i.bebida ? ` · ${minutos(minDesde(i.enviadoEm))}` : ''),
          pago ? h('span', { class: 'etiqueta pago' }, `✓ Pago (parcial ${i.parcial})`) : null,
          i.peloCliente && i.status === 'Pendente' ? h('span', { class: 'etiqueta celular' }, '📱 Pedido pelo cliente · confira') : null,
          ` ${hora(i.lancadoEm)} · ${i.lancadoPor}`,
          cancelado && i.canceladoPor ? ` · cancelado por ${i.canceladoPor}` : '')),
      h('div', { class: 'item-valor' }, moeda(i.total))),
    aberta && !cancelado && !pago ? h('div', { class: 'item-acoes' },
      h('button', { class: 'btn pequeno', onclick: () => editarItem(c, i) }, 'Editar'),
      h('button', { class: 'btn pequeno perigo-leve', onclick: () => removerItem(i) },
        i.status === 'Pendente' ? 'Remover' : 'Cancelar')) : null);
}

// ---------- Adicionar item

function escolherProduto(c) {
  const busca = h('input', { type: 'search', placeholder: 'Buscar produto…' });
  const abas = h('div', { class: 'abas' });
  const grade = h('div', { class: 'grade-produtos' });
  let categoria = null;

  const desenharGrade = () => {
    const termo = busca.value.trim().toLowerCase();
    const produtos = cardapio
      .filter(cat => termo || categoria === null || cat.id === categoria)
      .flatMap(cat => cat.produtos)
      .filter(p => !termo || p.nome.toLowerCase().includes(termo));
    encher(grade, ...(produtos.length
      ? produtos.map(p => semOpcoes(p) && !p.precoLivre
        // Sem ingredientes nem adicionais (bebidas, porções): 1 toque já lança; ⚙ abre as opções.
        ? h('div', { class: 'produto-rapido' },
          h('button', { class: 'produto', onclick: e => adicionarRapido(c, p, e.currentTarget) },
            h('span', { class: 'produto-nome' }, p.nome),
            h('span', { class: 'produto-preco' }, moeda(p.preco)),
            h('span', { class: 'produto-dica' }, '1 toque adiciona')),
          h('button', { class: 'produto-opcoes', 'aria-label': `Opções de ${p.nome}`, title: 'Quantidade, observação…', onclick: () => opcoesItem(c, p) }, '⚙'))
        : h('button', { class: 'produto', onclick: () => opcoesItem(c, p) },
          h('span', { class: 'produto-nome' }, p.nome),
          h('span', { class: 'produto-preco' }, p.precoLivre ? '💲 digitar valor' : moeda(p.preco))))
      : [h('p', { class: 'vazio' }, cardapio.length ? 'Nenhum produto encontrado.' : 'Cardápio vazio. Cadastre produtos em "Cardápio".')]));
  };
  const desenharAbas = () => encher(abas, 
    h('button', { class: 'aba' + (categoria === null ? ' ativa' : ''), onclick: () => { categoria = null; desenharAbas(); desenharGrade(); } }, 'Todos'),
    ...cardapio.map(cat => h('button', {
      class: 'aba' + (categoria === cat.id ? ' ativa' : ''),
      onclick: () => { categoria = cat.id; desenharAbas(); desenharGrade(); },
    }, cat.nome)));
  busca.addEventListener('input', desenharGrade);
  desenharAbas();
  desenharGrade();

  const j = janela('Adicionar item', h('div', {}, busca, abas, grade),
    [h('button', { class: 'btn primario', onclick: () => j.fechar() }, 'Concluir')], { larga: true });
}

const semOpcoes = p => !p.ingredientes.length && !p.adicionais.length;

/** Lança 1 unidade direto (bebida sai "agora", como no padrão). "Desfazer" tira o item enquanto não foi enviado. */
async function adicionarRapido(c, p, botao) {
  botao.disabled = true;
  const r = await tentar(() => api.post(`/comandas/${c.id}/itens`, { produtoId: p.id, quantidade: 1 }));
  botao.disabled = false;
  if (!r) return;
  botao.classList.remove('adicionado'); void botao.offsetWidth; botao.classList.add('adicionado');
  const novo = r.itens.filter(i => i.produtoId === p.id && i.status === 'Pendente').at(-1);
  toast(`+1 ${p.nome}`, 'ok', 4000, novo ? {
    rotulo: 'Desfazer',
    fn: async () => { const d = await tentar(() => api.del(`/comandas/${c.id}/itens/${novo.id}`)); if (d) desenhar(d.comanda ?? d); },
  } : null);
  desenhar(r);
}

/** Janela de opções de um item (novo ou edição). */
function opcoesItem(c, produto, existente) {
  let qtd = existente?.quantidade ?? 1;
  const ingredientes = produto?.ingredientes ?? [];
  const adicionais = produto?.adicionais ?? [];

  // Quantas unidades de cada ingrediente foram tiradas (id → n). Itens antigos só têm o nome em semIngredientes.
  const tirados = new Map(ingredientes.map(i => [i.id,
    existente?.retirados?.find(r => r.nome === i.nome)?.quantidade
      ?? (existente?.semIngredientes.includes(i.nome) ? (i.quantidade ?? 1) : 0)]).filter(([, n]) => n > 0));
  // Na edição, o desconto por ingrediente tirado é o da época do pedido.
  const descontoDe = i => existente?.retirados?.find(r => r.nome === i.nome)?.desconto ?? i.descontoAoTirar ?? 0;
  // Adicionais escolhidos: id → quantidade (2 ovos). Na edição, vem do que já estava no item.
  const colocados = new Map(adicionais.map(a => [a.id, existente?.adicionais.find(x => x.nome === a.nome)?.quantidade ?? 0])
    .filter(([, n]) => n > 0));
  // Bebida: o cliente escolhe se recebe agora ou junto com o lanche (só enquanto não foi enviada).
  const ehBebida = existente ? existente.bebida
    : cardapio.some(cat => cat.bebida && cat.produtos.some(p => p.id === produto.id));
  let entregarAgora = existente ? existente.entregarAgora : true;
  const podeEscolherEntrega = ehBebida && (!existente || existente.status === 'Pendente');
  const botoesEntrega = [[true, '🥤 Agora'], [false, '🍔 Junto com o lanche']].map(([valor, rotulo]) =>
    h('button', { type: 'button', class: 'segmento', onclick: () => { entregarAgora = valor; marcarEntrega(); } }, rotulo));
  const marcarEntrega = () => botoesEntrega.forEach((b, k) => b.classList.toggle('ativo', (k === 0) === entregarAgora));
  marcarEntrega();

  const obs = h('textarea', { rows: 2, maxlength: 200, placeholder: 'Ex.: bem passado, sem sal…' }, existente?.observacao || '');
  // Comer aqui/levar/retirada: começa igual à comanda; trocar vale só para este item.
  const consumo = seletorConsumo(existente?.consumo ?? c.consumo ?? 'Aqui');
  const qtdEl = h('span', { class: 'qtd' }, qtd);
  const botao = h('button', { class: 'btn primario', onclick: () => salvar() });

  // Preço livre ("Diversos"): o atendente digita o valor de uma unidade.
  const livre = !!produto?.precoLivre;
  let precoBase = existente ? existente.precoUnitario : produto.preco;
  const valorLivre = h('input', { type: 'text', inputmode: 'decimal', class: 'valor-grande', placeholder: '0,00',
    value: livre && precoBase > 0 ? valorParaCampo(precoBase) : '' });
  valorLivre.addEventListener('input', () => { const v = lerValor(valorLivre.value); precoBase = v > 0 ? v : 0; atualizar(); });
  if (livre) obs.placeholder = 'O que é? Ex.: bala, cigarro, lanche fora do cardápio…';
  // Na edição, adicional que já estava mantém o preço original.
  const precoAdicional = a => existente?.adicionais.find(x => x.nome === a.nome)?.preco ?? a.preco;
  const removidos = () => ingredientes.filter(i => tirados.has(i.id));
  // Tirado com desconto próprio (hambúrguer) já acerta o preço sozinho: troca é só o que tirou sem valor.
  const removidosSemDesconto = () => removidos().filter(i => !(descontoDe(i) > 0));
  const desconto = () => descontoTotal(ingredientes, tirados, precoBase, descontoDe);
  const textosRemovidos = () => removidos().map(i => textoRetirada(i.nome, tirados.get(i.id), i.quantidade ?? 1));
  // Para a conta e para a janela de troca: "2x Ovo" com o preço das 2 unidades.
  const adicionados = () => adicionais.filter(a => colocados.has(a.id)).map(a => ({
    ...a, nome: textoAdicional(a.nome, colocados.get(a.id)), preco: precoAdicional(a) * colocados.get(a.id),
  }));
  const mesmos = (a, b) => a.length === b.length && a.every(n => b.includes(n));
  // A troca já combinada continua valendo enquanto o atendente não mexer no que tirou/colocou.
  const trocaMantida = () => !!existente?.ajusteTroca
    && mesmos(textosRemovidos(), existente.semIngredientes)
    && mesmos(adicionados().map(a => a.nome), existente.adicionais.map(a => textoAdicional(a.nome, a.quantidade)));
  const atualizar = () => {
    qtdEl.textContent = qtd;
    atualizarResumo();
    const extras = adicionados().reduce((s, a) => s + a.preco, 0) + (trocaMantida() ? existente.ajusteTroca : 0) - desconto();
    botao.textContent = `${existente ? 'Salvar' : 'Adicionar'} · ${moeda((precoBase + extras) * qtd)}`;
  };
  const resumoAdicionais = h('summary', {});
  const atualizarResumo = () => {
    const escolhidos = adicionados().map(a => a.nome);
    resumoAdicionais.textContent = escolhidos.length ? `+ Adicionais · ${escolhidos.join(', ')}` : `+ Adicionais (${adicionais.length})`;
  };

  const conteudo = h('div', { class: 'opcoes-item' },
    podeEscolherEntrega ? h('fieldset', {},
      h('legend', {}, 'Quando entregar a bebida?'),
      h('div', { class: 'segmentos' }, botoesEntrega),
      h('small', { class: 'sutil' }, 'Agora: sai um cupom só de bebidas. Junto: vai no cupom da cozinha, com o lanche.')) : null,
    livre ? campo('Valor (R$)', valorLivre, 'Valor de uma unidade.') : null,
    h('div', { class: 'stepper' },
      h('button', { class: 'btn', onclick: () => { if (qtd > 1) { qtd--; atualizar(); } } }, '−'),
      qtdEl,
      h('button', { class: 'btn', onclick: () => { if (qtd < 99) { qtd++; atualizar(); } } }, '+')),
    !produto ? h('p', { class: 'aviso' }, 'Este produto não está mais ativo no cardápio: só dá para mudar quantidade e observação.') : null,
    ingredientes.length ? h('fieldset', {},
      h('legend', {}, 'Ingredientes · toque para tirar'),
      chipsIngredientes(ingredientes, tirados, atualizar, descontoDe)) : null,
    // Adicionais recolhidos: lista longa (20+) empurrava os ingredientes para fora da tela.
    adicionais.length ? h('details', { class: 'adicionais', open: colocados.size > 0 },
      resumoAdicionais,
      listaAdicionais(adicionais, colocados, atualizar, precoAdicional)) : null,
    campo(livre ? 'Descrição / observação' : 'Observação', obs),
    h('fieldset', {}, h('legend', {}, 'Este item é para'), consumo.el),
    existente?.status === 'Enviado' ? h('p', { class: 'aviso' }, 'Este item já está na cozinha: ao salvar, será impresso um aviso de ALTERAÇÃO.') : null);

  const salvar = () => ocupado(botao, async () => {
    if (livre && !(lerValor(valorLivre.value) > 0)) { toast('Digite o valor do item.', 'aviso'); valorLivre.focus(); return; }
    // Tirou ingrediente e colocou adicional: o atendente avalia quanto cobrar.
    let ajusteTroca = 0;
    if (!produto) ajusteTroca = null;
    else if (removidosSemDesconto().length && adicionados().length) {
      if (trocaMantida()) ajusteTroca = null;
      else {
        ajusteTroca = await avaliarTroca(produto.nome, precoBase - desconto(), removidosSemDesconto(), adicionados(), qtd);
        if (ajusteTroca === null) return;
      }
    }
    const corpo = {
      produtoId: existente?.produtoId ?? produto.id,
      quantidade: qtd,
      observacao: obs.value,
      semIngredienteIds: produto ? idsTirados(tirados) : null,
      adicionalIds: produto ? idsRepetidos(colocados) : null,
      ajusteTroca,
      entregarAgora: podeEscolherEntrega ? entregarAgora : null,
      consumo: consumo.valor(),
      valor: livre ? lerValor(valorLivre.value) : null,
    };
    const r = existente
      ? await tentar(() => api.put(`/comandas/${c.id}/itens/${existente.id}`, corpo))
      : await tentar(() => api.post(`/comandas/${c.id}/itens`, corpo));
    if (!r) return;
    j.fechar();
    if (existente) { avisarImpressao(r.impressao); desenhar(r.comanda); }
    else { toast(`${qtd}x ${produto.nome} adicionado`); desenhar(r); }
  });

  atualizar();
  const j = janela(existente ? `Editar · ${existente.nomeProduto}` : produto.nome, conteudo,
    [h('button', { class: 'btn', onclick: () => j.fechar() }, 'Cancelar'), botao]);
  if (livre) setTimeout(() => valorLivre.focus(), 50);
}

/**
 * Janela de troca: compara o que saiu (valor de troca dos ingredientes) com o que entrou (adicionais)
 * e o atendente escolhe o preço. Devolve o ajuste por unidade (zero ou negativo) ou null se voltar.
 */
function avaliarTroca(nomeProduto, base, removidos, adicionados, qtd) {
  return new Promise(resolve => {
    let resposta = null;
    const R = removidos.reduce((s, i) => s + (i.valorTroca ?? 0), 0);
    const A = adicionados.reduce((s, a) => s + a.preco, 0);
    const dif = Math.round((A - R) * 100) / 100;
    const semValor = removidos.filter(i => i.valorTroca == null);

    const lista = (titulo, sinal, itens, total) => h('div', { class: 'troca-lado' },
      h('div', { class: 'troca-titulo' }, titulo),
      itens.map(([nome, valor]) => h('div', { class: 'troca-linha' },
        h('span', {}, `${sinal} ${nome}`),
        valor == null ? h('span', { class: 'sutil' }, 'sem valor') : h('span', {}, moeda(valor)))),
      h('div', { class: 'troca-linha troca-total' }, h('span', {}, 'Total'), h('span', {}, moeda(total))));

    // Opções de preço (por unidade). Ajuste = preço escolhido − (lanche + adicionais).
    const opcoes = [{ id: 'adicionais', rotulo: 'Cobrar os adicionais', ajuste: 0 }];
    if (R > 0 && dif !== 0)
      opcoes.push({ id: 'diferenca', rotulo: dif > 0 ? 'Cobrar só a diferença' : 'Descontar a diferença', ajuste: Math.max(-R, -(base + A)) });
    opcoes.push({ id: 'manter', rotulo: 'Manter o preço do lanche', ajuste: -A });

    const confirmarBtn = h('button', { class: 'btn primario', disabled: true, onclick: () => ok() }, 'Confirmar');
    const outro = h('input', { type: 'text', inputmode: 'decimal', placeholder: valorParaCampo(base), disabled: true });
    const erro = h('div', { class: 'troca-erro' });
    let escolhida = null;
    const escolher = id => { escolhida = id; outro.disabled = id !== 'outro'; if (id === 'outro') outro.focus(); confirmarBtn.disabled = false; erro.textContent = ''; };
    const radio = id => h('input', { type: 'radio', name: 'troca', onchange: () => escolher(id) });
    const variacao = ajuste => {
      const v = Math.round((A + ajuste) * 100) / 100;
      return v === 0 ? 'mesmo preço' : (v > 0 ? `+${moeda(v)}` : `−${moeda(-v)}`);
    };

    const ok = () => {
      let ajuste = opcoes.find(o => o.id === escolhida)?.ajuste;
      if (escolhida === 'outro') {
        const v = lerValor(outro.value);
        if (!outro.value.trim() || Number.isNaN(v) || v < 0) { erro.textContent = 'Informe o preço do lanche.'; outro.focus(); return; }
        if (v > base + A) { erro.textContent = `O máximo é ${moeda(base + A)} (lanche + adicionais).`; outro.focus(); return; }
        ajuste = Math.round((v - base - A) * 100) / 100;
      }
      resposta = ajuste;
      j.fechar();
    };
    outro.addEventListener('keydown', e => { if (e.key === 'Enter') ok(); });

    const conteudo = h('div', { class: 'troca' },
      h('div', { class: 'troca-comparacao' },
        lista('Retirado', '−', removidos.map(i => [i.nome, i.valorTroca]), R),
        lista('Adicionado', '+', adicionados.map(a => [a.nome, a.preco]), A)),
      h('div', { class: 'troca-diferenca ' + (dif > 0 ? 'mais' : dif < 0 ? 'menos' : 'igual') },
        dif > 0 ? `Colocou ${moeda(dif)} a mais do que tirou` :
        dif < 0 ? `Tirou ${moeda(-dif)} a mais do que colocou` : 'Tirou e colocou o mesmo valor'),
      semValor.length ? h('p', { class: 'aviso' },
        `${semValor.map(i => i.nome).join(', ')} não ${semValor.length > 1 ? 'têm' : 'tem'} valor de troca. `,
        'Avalie no olho ou cadastre o valor em Cardápio → Ingredientes.') : null,
      h('div', { class: 'troca-titulo' }, `Quanto cobrar pelo ${nomeProduto}?` + (qtd > 1 ? ' (por unidade)' : '')),
      opcoes.map(o => h('label', { class: 'troca-opcao' }, radio(o.id),
        h('span', { class: 'troca-rotulo' }, o.rotulo, h('small', {}, variacao(o.ajuste))),
        h('strong', {}, moeda(base + A + o.ajuste)))),
      h('label', { class: 'troca-opcao' }, radio('outro'),
        h('span', { class: 'troca-rotulo' }, 'Outro valor'), outro),
      erro,
      h('p', { class: 'sutil' }, `Preço do lanche: ${moeda(base)}`));

    const j = janela('Troca de ingrediente', conteudo,
      [h('button', { class: 'btn', onclick: () => j.fechar() }, 'Voltar'), confirmarBtn],
      { aoFechar: () => resolve(resposta) });
  });
}

function editarItem(c, item) {
  const produto = cardapio.flatMap(cat => cat.produtos).find(p => p.id === item.produtoId);
  opcoesItem(c, produto, item);
}

async function removerItem(item) {
  const enviado = item.status === 'Enviado';
  const ok = await confirmar(enviado ? 'Cancelar item' : 'Remover item',
    enviado
      ? `"${item.quantidade}x ${item.nomeProduto}" já está na cozinha. Será impresso um aviso de CANCELADO.`
      : `Remover "${item.quantidade}x ${item.nomeProduto}"?`,
    { textoSim: enviado ? 'Cancelar item' : 'Remover', perigo: true });
  if (!ok) return;
  const r = await tentar(() => api.del(`/comandas/${comandaId}/itens/${item.id}`));
  if (r) { avisarImpressao(r.impressao); desenhar(r.comanda); }
}

// ---------- Ações da comanda

async function enviar(botao) {
  const r = await ocupado(botao, () => tentar(() => api.post(`/comandas/${comandaId}/enviar`)));
  if (r) { avisarImpressao(r.impressao); desenhar(r.comanda); }
}

async function imprimir(botao, acao) {
  const r = await ocupado(botao, () => tentar(() => api.post(`/comandas/${comandaId}/${acao}`)));
  if (r) avisarImpressao(r.impressao);
}

function irFechar() {
  // Itens ainda não enviados podem ser pagos antes (balcão): vão para a cozinha ao fechar, com PAGO no cupom.
  location.hash = `#/comanda/${comandaId}/fechar`;
}

async function cancelarComanda(c) {
  const motivo = await perguntar('Cancelar comanda',
    `Cancelar toda a comanda "${c.identificacao}"? Os itens que já estão na cozinha sairão num aviso de CANCELADO. Motivo (opcional):`,
    { textoSim: 'Cancelar comanda' });
  if (motivo === null) return;
  const r = await tentar(() => api.post(`/comandas/${c.id}/cancelar`, { motivo }));
  if (r) { avisarImpressao(r.impressao); toast('Comanda cancelada.'); location.hash = '#/'; }
}

/** Só o nome do cliente, num toque (mesa, tipo e forma de consumo ficam como estão; não imprime nada). */
async function editarNomeCliente(c) {
  const nome = await perguntar(c.cliente ? 'Trocar nome do cliente' : 'Nome do cliente', 'Nome',
    { valor: c.cliente || '', textoSim: 'Salvar', max: 40, dica: c.tipo === 'Mesa' ? 'Ex.: João' : 'Ex.: João, moto azul…' });
  if (nome === null || nome === (c.cliente || '')) return;
  const r = await tentar(() => api.put(`/comandas/${c.id}`, { tipo: c.tipo, mesa: c.mesa, cliente: nome, consumo: c.consumo }));
  if (!r) return;
  if (r.impressao) avisarImpressao(r.impressao);
  toast(nome ? `Cliente: ${nome}` : 'Nome do cliente removido.');
  desenhar(r.comanda);
}

const minDesde = d => Math.max(0, Math.floor((Date.now() - new Date(d)) / 60000));

/** Lanches na cozinha (botão Pronto) e previsão para os ainda não enviados: máx(piso, (fila + estes) × min por lanche). */
function blocoCozinha(c, cozinha) {
  const naCozinha = c.itens.filter(i => i.status === 'Enviado' && !i.bebida && !i.prontoEm);
  const novos = c.status === 'Aberta' ? contarLanches(c.itens.filter(i => i.status === 'Pendente')) : 0;
  const prev = novos ? previsao(cozinha, novos) : null;
  if (!naCozinha.length && !prev) return null;
  const qtd = contarLanches(naCozinha);
  const desde = naCozinha.map(i => i.enviadoEm).sort()[0];
  return h('div', {},
    naCozinha.length ? h('div', { class: 'fila-item' },
      h('span', { class: 'fila-texto' }, h('strong', {}, `🍳 ${qtd} ${qtd === 1 ? 'lanche' : 'lanches'} na cozinha`),
        h('small', { class: 'sutil' }, ` há ${minutos(minDesde(desde))}`)),
      h('button', { class: 'btn sucesso', onclick: e => marcarPronto(e.currentTarget, c) }, '✓ Pronto')) : null,
    prev ? h('div', { class: 'previsao' },
      `⏱ Se enviar agora: ~${minutos(prev)}`,
      h('small', { class: 'sutil' }, ` (${cozinha.lanchesNaFila} na fila + ${novos} deste pedido × ${String(cozinha.minutosPorLanche).replace('.', ',')} min)`)) : null);
}

async function marcarPronto(botao, c) {
  const r = await ocupado(botao, () => tentar(() => api.post(`/comandas/${c.id}/pronto`)));
  if (r) { toast('Pedido pronto ✓'); desenhar(r); }
}

async function editarCabecalho(c) {
  const painel = await tentar(() => api.get('/painel'));
  if (!painel) return;
  const tipo = h('select', {},
    h('option', { value: 'Mesa', selected: c.tipo === 'Mesa' }, 'Mesa'),
    h('option', { value: 'Balcao', selected: c.tipo === 'Balcao' }, 'Balcão'));
  const mesa = h('select', {}, Array.from({ length: painel.quantidadeMesas }, (_, k) =>
    h('option', { value: k + 1, selected: c.mesa === k + 1 },
      `Mesa ${k + 1}` + (painel.comandas.some(x => x.tipo === 'Mesa' && x.mesa === k + 1 && x.id !== c.id) ? ' (ocupada)' : ''))));
  const cliente = h('input', { type: 'text', maxlength: 40, value: c.cliente || '' });
  const consumo = seletorConsumo(c.consumo ?? 'Aqui', () => sync());
  const naCozinha = c.itens.some(i => i.status === 'Enviado');
  const campoMesa = campo('Mesa', mesa);
  const aviso = h('p', { class: 'aviso' });
  // Outras comandas abertas em cada mesa (a mesa de destino pode estar ocupada: ficam comandas separadas).
  const outras = n => painel.comandas.filter(x => x.tipo === 'Mesa' && x.mesa === n && x.id !== c.id);
  const sync = () => {
    campoMesa.hidden = tipo.value !== 'Mesa';
    const mudou = tipo.value !== c.tipo || (tipo.value === 'Mesa' && Number(mesa.value) !== c.mesa);
    const ocupada = tipo.value === 'Mesa' ? outras(Number(mesa.value)) : [];
    const mudouConsumo = consumo.valor() !== c.consumo;
    encher(aviso,
      ocupada.length ? `A mesa ${mesa.value} já tem ${ocupada.length} comanda(s) aberta(s) (${ocupada.map(x => x.cliente || `#${x.id}`).join(', ')}). `
        + 'Esta conta continua separada: a mesa fica com mais de uma comanda. ' : '',
      mudou ? 'Ao salvar, sai um aviso de MUDOU DE MESA no balcão e, se houver itens em preparo, na cozinha. '
        : mudouConsumo && naCozinha ? 'Ao salvar, sai um aviso de ALTERAÇÃO na cozinha (itens em preparo). ' : '',
      mudouConsumo ? 'Itens marcados de outro jeito continuam como estão.' : '');
    aviso.hidden = !mudou && !mudouConsumo;
  };
  tipo.addEventListener('change', sync);
  mesa.addEventListener('change', sync);
  sync();
  const botao = h('button', { class: 'btn primario', onclick: () => ocupado(botao, async () => {
    const r = await tentar(() => api.put(`/comandas/${c.id}`, {
      tipo: tipo.value, mesa: tipo.value === 'Mesa' ? Number(mesa.value) : null, cliente: cliente.value, consumo: consumo.valor(),
    }));
    if (!r) return;
    j.fechar();
    if (r.impressao) avisarImpressao(r.impressao);
    desenhar(r.comanda);
  }) }, 'Salvar');
  const j = janela('Mesa / cliente', h('div', {}, campo('Tipo', tipo), campoMesa,
    h('fieldset', {}, h('legend', {}, 'Onde vai comer?'), consumo.el), campo('Nome do cliente', cliente), aviso),
    [h('button', { class: 'btn', onclick: () => j.fechar() }, 'Cancelar'), botao]);
}
