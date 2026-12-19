import { api, tentar } from '../api.js';
import { h, moeda, lerValor, valorParaCampo, janela, campo, confirmar, toast, ocupado, encher } from '../ui.js';

let raiz, aba = 'produtos';
const ABAS = { produtos: 'Produtos', categorias: 'Categorias', ingredientes: 'Ingredientes', adicionais: 'Adicionais' };

export async function render(app) { raiz = app; await desenhar(); }
export function aoEvento(evento) { if (evento === 'cardapio' && !document.querySelector('.janela')) desenhar(); }

async function desenhar() {
  const [produtos, categorias, ingredientes, adicionais] = await Promise.all(
    ['/produtos', '/categorias', '/ingredientes', '/adicionais'].map(u => tentar(() => api.get(u))));
  if (!produtos || !raiz.isConnected) return;
  const d = { produtos, categorias, ingredientes, adicionais };

  const conteudo = {
    produtos: () => listaProdutos(d),
    categorias: () => listaSimples(categorias, c => [c.nome, `${c.qtdProdutos} produto(s)`, c.bebida && 'bebidas', !c.ativo && 'inativa'], c => formCategoria(c)),
    ingredientes: () => listaSimples(ingredientes, i => [i.nome,
      i.descontoAoTirar != null ? `tirar −${moeda(i.descontoAoTirar)}` : null,
      i.valorTroca != null ? `troca ${moeda(i.valorTroca)}` : 'troca sem valor', `usado em ${i.qtdProdutos} produto(s)`].filter(Boolean), i => formIngrediente(i)),
    adicionais: () => listaSimples(adicionais, a => [a.nome, moeda(a.preco), !a.ativo && 'inativo'], a => formAdicional(a)),
  }[aba];

  const novo = {
    produtos: () => categorias.length ? formProduto(null, d) : toast('Crie uma categoria primeiro (ex.: Lanches, Bebidas).', 'aviso', 5000),
    categorias: () => formCategoria(null),
    ingredientes: () => formIngrediente(null),
    adicionais: () => formAdicional(null),
  }[aba];

  encher(raiz, 
    h('div', { class: 'cabecalho' },
      h('h1', {}, 'Cardápio'),
      h('button', { class: 'btn primario', onclick: novo }, '+ Novo')),
    h('div', { class: 'abas' }, Object.entries(ABAS).map(([k, v]) =>
      h('button', { class: 'aba' + (aba === k ? ' ativa' : ''), onclick: () => { aba = k; desenhar(); } }, v))),
    conteudo());
}

function listaSimples(itens, colunas, editar) {
  if (!itens.length) return h('p', { class: 'vazio' }, 'Nada cadastrado ainda.');
  return h('div', { class: 'tabela' }, itens.map(x => {
    const [titulo, ...resto] = colunas(x);
    return h('button', { class: 'tabela-linha', onclick: () => editar(x) },
      h('strong', {}, titulo), h('span', { class: 'sutil' }, resto.filter(Boolean).join(' · ')));
  }));
}

function listaProdutos(d) {
  if (!d.produtos.length) return h('p', { class: 'vazio' }, 'Nenhum produto. Toque em "+ Novo" para cadastrar.');
  const grupos = new Map();
  for (const p of d.produtos) {
    if (!grupos.has(p.categoria)) grupos.set(p.categoria, []);
    grupos.get(p.categoria).push(p);
  }
  const linha = p => h('button', { class: 'tabela-linha' + (p.ativo ? '' : ' inativo'), onclick: () => formProduto(p, d) },
    h('strong', {}, p.nome),
    h('span', { class: 'sutil' }, [
      p.precoLivre ? 'valor digitado na hora' : moeda(p.preco),
      p.ingredienteIds.length && `${p.ingredienteIds.length} ingred.`,
      p.adicionalIds.length && `${p.adicionalIds.length} adicionais`,
      !p.ativo && 'inativo',
    ].filter(Boolean).join(' · ')));
  return h('div', {}, [...grupos].map(([cat, ps]) =>
    h('section', {}, h('h2', {}, cat), h('div', { class: 'tabela' }, ps.map(linha)))));
}

/** Janela genérica de cadastro com botões Salvar / Excluir. */
function formulario(titulo, corpo, { salvar, excluir, textoExcluir }) {
  const btnSalvar = h('button', { class: 'btn primario', onclick: () => ocupado(btnSalvar, async () => {
    const r = await salvar(); // undefined = erro (já avisado); false = validação local
    if (r !== undefined && r !== false) { j.fechar(); desenhar(); }
  }) }, 'Salvar');
  const acoes = [h('button', { class: 'btn', onclick: () => j.fechar() }, 'Cancelar'), btnSalvar];
  if (excluir) acoes.unshift(h('button', { class: 'btn perigo-leve', style: { marginRight: 'auto' }, onclick: async () => {
    if (!await confirmar('Excluir', textoExcluir, { textoSim: 'Excluir', perigo: true })) return;
    if (await excluir() !== undefined) { j.fechar(); desenhar(); }
  } }, 'Excluir'));
  const j = janela(titulo, corpo, acoes, { larga: true });
}

const salvarVia = (id, url, corpo) => tentar(() => id ? api.put(`${url}/${id}`, corpo) : api.post(url, corpo));

function lerPreco(input) {
  const v = lerValor(input.value);
  if (Number.isNaN(v) || v < 0) { toast('Preço inválido.', 'erro'); input.focus(); return null; }
  return v;
}

function formProduto(p, d) {
  const nome = h('input', { type: 'text', value: p?.nome ?? '', maxlength: 80 });
  const preco = h('input', { type: 'text', inputmode: 'decimal', value: p ? valorParaCampo(p.preco) : '', placeholder: '0,00' });
  const categoria = h('select', {}, d.categorias.map(c => h('option', { value: c.id, selected: p?.categoriaId === c.id }, c.nome)));
  const descricao = h('input', { type: 'text', value: p?.descricao ?? '', maxlength: 300 });
  const ativo = h('input', { type: 'checkbox', checked: p ? p.ativo : true });
  // "Diversos": o atendente digita o valor ao lançar (o preço aqui, se houver, é só sugestão).
  const livre = h('input', { type: 'checkbox', checked: !!p?.precoLivre });

  // Listas de marcação com opção de criar na hora.
  // Ingredientes: id → quantidade no produto (Hambúrguer Duplo = 2 hambúrgueres).
  const marcados = {
    ing: new Map(p?.ingredientes?.map(i => [i.ingredienteId, i.quantidade]) ?? (p?.ingredienteIds ?? []).map(id => [id, 1])),
    ad: new Set(p?.adicionalIds ?? []),
  };
  const caixaIng = h('div', { class: 'checks' });
  const caixaAd = h('div', { class: 'checks' });
  const desenharChecks = () => {
    encher(caixaIng, ...d.ingredientes.map(i => chkIngrediente(i)));
    encher(caixaAd, ...d.adicionais.map(a => chk(marcados.ad, a.id, `${a.nome} (+${moeda(a.preco)})`)));
  };
  // Marcado mostra a quantidade: 1 é o normal; 2 ou mais quando o lanche leva repetido.
  const chkIngrediente = i => {
    const el = h('input', { type: 'checkbox', checked: marcados.ing.has(i.id) });
    const qtd = h('select', { class: 'qtd-ing', 'aria-label': `Quantidade de ${i.nome}`, title: 'Quantos o lanche leva' },
      Array.from({ length: 10 }, (_, k) => h('option', { value: k + 1, selected: (marcados.ing.get(i.id) ?? 1) === k + 1 }, `${k + 1}×`)));
    qtd.hidden = !el.checked;
    el.addEventListener('change', () => {
      if (el.checked) marcados.ing.set(i.id, Number(qtd.value)); else marcados.ing.delete(i.id);
      qtd.hidden = !el.checked;
    });
    qtd.addEventListener('change', () => marcados.ing.set(i.id, Number(qtd.value)));
    return h('div', { class: 'check-ing' }, h('label', { class: 'check' }, el, i.nome), qtd);
  };
  const chk = (set, id, texto) => {
    const el = h('input', { type: 'checkbox', checked: set.has(id) });
    el.addEventListener('change', () => el.checked ? set.add(id) : set.delete(id));
    return h('label', { class: 'check' }, el, texto);
  };
  const criarRapido = (tipo) => {
    const n = h('input', { type: 'text', placeholder: tipo === 'ing' ? 'Novo ingrediente' : 'Novo adicional', maxlength: 60 });
    const pr = tipo === 'ad' ? h('input', { type: 'text', inputmode: 'decimal', placeholder: 'Preço', class: 'curto' }) : null;
    const add = h('button', { class: 'btn pequeno', onclick: () => ocupado(add, async () => {
      if (!n.value.trim()) return;
      if (tipo === 'ing') {
        const r = await tentar(() => api.post('/ingredientes', { nome: n.value }));
        if (r) { d.ingredientes.push({ id: r.id, nome: n.value.trim() }); marcados.ing.set(r.id, 1); }
      } else {
        const v = lerPreco(pr); if (v === null) return;
        const r = await tentar(() => api.post('/adicionais', { nome: n.value, preco: v, ativo: true }));
        if (r) { d.adicionais.push({ id: r.id, nome: n.value.trim(), preco: v }); marcados.ad.add(r.id); }
      }
      n.value = ''; if (pr) pr.value = '';
      desenharChecks();
    }) }, 'Criar');
    return h('div', { class: 'criar-rapido' }, n, pr, add);
  };
  desenharChecks();

  formulario(p ? `Editar · ${p.nome}` : 'Novo produto', h('div', { class: 'form-grade' },
    campo('Nome', nome),
    campo('Preço (R$)', preco),
    campo('Categoria', categoria),
    campo('Descrição (opcional)', descricao),
    h('label', { class: 'check' }, ativo, 'Ativo (aparece na tela de pedidos)'),
    h('label', { class: 'check' }, livre, 'Preço livre: digitar o valor ao lançar (ex.: Diversos). Não aparece no pedido pelo celular.'),
    h('fieldset', { class: 'inteiro' }, h('legend', {}, 'Ingredientes (o atendente pode retirar: "sem cebola")'),
      h('small', { class: 'sutil' }, 'Leva mais de um (ex.: Duplo = 2× Hambúrguer)? Escolha a quantidade ao lado: o cliente pode tirar 1 ou todos.'),
      caixaIng, criarRapido('ing')),
    h('fieldset', { class: 'inteiro' }, h('legend', {}, 'Adicionais pagos permitidos'), caixaAd, criarRapido('ad'))),
  {
    salvar: async () => {
      const v = livre.checked && !preco.value.trim() ? 0 : lerPreco(preco); if (v === null) return false;
      return salvarVia(p?.id, '/produtos', {
        nome: nome.value, preco: v, categoriaId: Number(categoria.value), descricao: descricao.value, ativo: ativo.checked,
        precoLivre: livre.checked,
        ingredienteIds: [...marcados.ing.keys()], adicionalIds: [...marcados.ad],
        ingredientes: [...marcados.ing].map(([ingredienteId, quantidade]) => ({ ingredienteId, quantidade })),
      });
    },
    excluir: p && (() => tentar(() => api.del(`/produtos/${p.id}`))),
    textoExcluir: `Excluir "${p?.nome}"? Pedidos antigos não são afetados. Se quiser só esconder, desmarque "Ativo".`,
  });
}

function formCategoria(c) {
  const nome = h('input', { type: 'text', value: c?.nome ?? '', maxlength: 60, placeholder: 'Ex.: Lanches, Bebidas, Porções' });
  const ordem = h('input', { type: 'number', value: c?.ordem ?? 0 });
  const ativo = h('input', { type: 'checkbox', checked: c ? c.ativo : true });
  const bebida = h('input', { type: 'checkbox', checked: !!c?.bebida });
  formulario(c ? 'Editar categoria' : 'Nova categoria', h('div', {},
    campo('Nome', nome), campo('Ordem de exibição', ordem, 'Menor aparece primeiro.'),
    h('label', { class: 'check' }, ativo, 'Ativa'),
    h('label', { class: 'check' }, bebida, 'É de bebidas (pergunta se o cliente quer agora ou junto com o lanche)')), {
    salvar: () => salvarVia(c?.id, '/categorias', { nome: nome.value, ordem: Number(ordem.value) || 0, ativo: ativo.checked, bebida: bebida.checked }),
    excluir: c && (() => tentar(() => api.del(`/categorias/${c.id}`))),
    textoExcluir: `Excluir a categoria "${c?.nome}"?`,
  });
}

function formIngrediente(i) {
  const nome = h('input', { type: 'text', value: i?.nome ?? '', maxlength: 60 });
  const valor = h('input', { type: 'text', inputmode: 'decimal', value: i?.valorTroca != null ? valorParaCampo(i.valorTroca) : '', placeholder: 'sem valor' });
  const desconto = h('input', { type: 'text', inputmode: 'decimal', value: i?.descontoAoTirar != null ? valorParaCampo(i.descontoAoTirar) : '', placeholder: 'não muda o preço' });
  formulario(i ? 'Editar ingrediente' : 'Novo ingrediente', h('div', {},
    campo('Nome', nome),
    campo('Desconto ao tirar (R$ por unidade)', desconto,
      'Ex.: hambúrguer = 8,00 → tirar 1 do Duplo abate 8,00; tirar os 2 abate 16,00. Vazio = tirar não muda o preço (alface, tomate…).'),
    campo('Valor na troca (R$)', valor,
      'Quanto vale quando o cliente tira este ingrediente e coloca outro (ex.: bacon = 9,00). Só serve de referência para o atendente. Pode deixar vazio.')), {
    salvar: async () => {
      let v = null, dsc = null;
      if (valor.value.trim()) { v = lerPreco(valor); if (v === null) return false; }
      if (desconto.value.trim()) { dsc = lerPreco(desconto); if (dsc === null) return false; }
      return salvarVia(i?.id, '/ingredientes', { nome: nome.value, valorTroca: v, descontoAoTirar: dsc });
    },
    excluir: i && (() => tentar(() => api.del(`/ingredientes/${i.id}`))),
    textoExcluir: `Excluir "${i?.nome}"? Ele sai de todos os produtos.`,
  });
}

function formAdicional(a) {
  const nome = h('input', { type: 'text', value: a?.nome ?? '', maxlength: 60 });
  const preco = h('input', { type: 'text', inputmode: 'decimal', value: a ? valorParaCampo(a.preco) : '', placeholder: '0,00' });
  const ativo = h('input', { type: 'checkbox', checked: a ? a.ativo : true });
  formulario(a ? 'Editar adicional' : 'Novo adicional', h('div', {},
    campo('Nome', nome), campo('Preço (R$)', preco), h('label', { class: 'check' }, ativo, 'Ativo')), {
    salvar: async () => {
      const v = lerPreco(preco); if (v === null) return false;
      return salvarVia(a?.id, '/adicionais', { nome: nome.value, preco: v, ativo: ativo.checked });
    },
    excluir: a && (() => tentar(() => api.del(`/adicionais/${a.id}`))),
    textoExcluir: `Excluir "${a?.nome}"? Ele sai de todos os produtos.`,
  });
}
