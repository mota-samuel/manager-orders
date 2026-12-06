import { api, tentar } from '../api.js';
import { h, ocupado, encher } from '../ui.js';

export async function render(app, aoEntrar) {
  const info = await tentar(() => api.get('/registrar')) ?? { exigeCodigo: false };
  const nome = h('input', { type: 'text', placeholder: 'Seu nome', maxlength: 40, autocomplete: 'name' });
  // Clientes usam o mesmo Wi-Fi: com o código, só a equipe cadastra aparelho.
  const codigo = info.exigeCodigo
    ? h('input', { type: 'password', inputmode: 'numeric', placeholder: 'Código da equipe', maxlength: 8, autocomplete: 'off' })
    : null;
  const entrar = async () => {
    if (!nome.value.trim()) { nome.focus(); return; }
    if (codigo && !codigo.value.trim()) { codigo.focus(); return; }
    const u = await ocupado(botao, () => tentar(() => api.post('/registrar', { nome: nome.value, codigoEquipe: codigo?.value })));
    if (u) aoEntrar(u);
  };
  const botao = h('button', { class: 'btn primario grande', onclick: entrar }, 'Entrar');
  [nome, codigo].forEach(c => c?.addEventListener('keydown', e => { if (e.key === 'Enter') entrar(); }));

  encher(app, h('div', { class: 'registro' },
    h('img', { class: 'logo', src: 'img/logo.webp', alt: 'Tiu Dri Lanches - Irmão bem ti vi', width: 220, height: 220 }),
    h('h1', {}, 'Bem-vindo!'),
    h('p', {}, 'Primeiro acesso neste aparelho. Como você se chama?'),
    nome,
    codigo,
    codigo ? h('small', {}, 'Área da equipe. Cliente? Use o QR Code da sua mesa.') : null,
    botao,
    h('small', {}, 'O aparelho vai lembrar de você nos próximos acessos.')));
  nome.focus();
}
