import { api, tentar } from '../api.js';
import { h, ocupado, encher } from '../ui.js';

export function render(app, aoEntrar) {
  const nome = h('input', { type: 'text', placeholder: 'Seu nome', maxlength: 40, autocomplete: 'name' });
  const entrar = async () => {
    if (!nome.value.trim()) { nome.focus(); return; }
    const u = await ocupado(botao, () => tentar(() => api.post('/registrar', { nome: nome.value })));
    if (u) aoEntrar(u);
  };
  const botao = h('button', { class: 'btn primario grande', onclick: entrar }, 'Entrar');
  nome.addEventListener('keydown', e => { if (e.key === 'Enter') entrar(); });

  encher(app, h('div', { class: 'registro' },
    h('img', { class: 'logo', src: 'img/logo.webp', alt: 'Tiu Dri Lanches - Irmão bem ti vi', width: 220, height: 220 }),
    h('h1', {}, 'Bem-vindo!'),
    h('p', {}, 'Primeiro acesso neste aparelho. Como você se chama?'),
    nome,
    botao,
    h('small', {}, 'O aparelho vai lembrar de você nos próximos acessos.')));
  nome.focus();
}
