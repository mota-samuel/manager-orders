import { api, tentar } from '../api.js';
import { h, confirmar, ocupado, toast, encher } from '../ui.js';

/** SVG gerado no servidor (QRCoder) a partir do nosso próprio link. */
const qr = svg => { const d = h('div', { class: 'qr' }); d.innerHTML = svg; return d; };

export async function render(app, novos = false) {
  const d = await tentar(() => novos ? api.post('/mesas/qrcodes/novos') : api.get('/mesas/qrcodes'));
  if (!d) return;

  const gerarNovos = async botao => {
    const ok = await confirmar('Gerar novos QR Codes?',
      'Os cartões já impressos param de funcionar e precisam ser trocados. Use se alguém levou um cartão ou fotografou o QR para pedir de fora.',
      { textoSim: 'Gerar novos', perigo: true });
    if (ok) await ocupado(botao, async () => { await render(app, true); toast('Novos QR Codes gerados. Imprima e troque os cartões.'); });
  };

  const cartao = m => h('article', { class: 'cartao-mesa' },
    h('header', {},
      h('img', { src: 'img/logo.webp', alt: '', width: 64, height: 64 }),
      h('div', {}, h('strong', {}, d.nomeLoja), d.slogan ? h('small', {}, d.slogan) : null),
      h('span', { class: 'cartao-num' }, h('small', {}, 'MESA'), m.mesa)),
    h('h3', {}, 'Faça seu pedido pelo celular'),
    h('div', { class: 'cartao-qrs' + (d.wifiQrSvg ? '' : ' so-um') },
      d.wifiQrSvg ? h('div', { class: 'passo' },
        h('span', { class: 'passo-num' }, '1'),
        qr(d.wifiQrSvg),
        h('b', {}, 'Conecte no Wi-Fi'),
        h('small', {}, `Rede: ${d.wifiNome}`), d.wifiSenha ? h('small', {}, `Senha: ${d.wifiSenha}`) : null) : null,
      h('div', { class: 'passo' },
        h('span', { class: 'passo-num' }, d.wifiQrSvg ? '2' : '★'),
        qr(m.svg),
        h('b', {}, 'Veja o cardápio e peça'),
        h('small', {}, 'Aponte a câmera do celular'))),
    h('p', { class: 'cartao-rodape' }, 'Seu pedido é conferido pelo atendente antes de ir para a cozinha.'));

  encher(app,
    h('div', { class: 'cabecalho nao-imprimir' },
      h('a', { href: '#/config', class: 'voltar' }, '← Configurações'),
      h('div', { class: 'acoes-linha' },
        h('button', { class: 'btn', onclick: e => gerarNovos(e.currentTarget) }, 'Gerar novos códigos'),
        h('button', { class: 'btn primario', onclick: () => window.print() }, '🖨 Imprimir cartões'))),
    h('div', { class: 'nao-imprimir' },
      h('h1', {}, 'Cartões das mesas'),
      !d.ativo ? h('p', { class: 'aviso' }, 'O pedido pelo celular está DESLIGADO: os QR Codes só funcionam depois de ligar em Configurações.') : null,
      !d.wifiQrSvg ? h('p', { class: 'aviso' }, 'Informe o Wi-Fi em Configurações para o cartão ter também o QR que conecta o celular na rede.') : null,
      h('p', { class: 'sutil' }, `Os QR Codes apontam para ${d.endereco}. Teste com o seu celular antes de imprimir todos. `,
        'Imprima em papel A4 (2 cartões por folha), recorte e coloque num display de mesa.'),
      d.mesas[0] ? h('p', { class: 'sutil' }, 'Link da mesa 1: ', h('a', { href: d.mesas[0].url, target: '_blank' }, d.mesas[0].url)) : null),
    d.mesas.length
      ? h('div', { class: 'cartoes' }, d.mesas.map(cartao))
      : h('p', { class: 'vazio' }, 'Nenhuma mesa configurada.'));
}
