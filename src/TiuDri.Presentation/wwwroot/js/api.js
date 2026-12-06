import { toast } from './ui.js';

export class ErroApi extends Error {
  constructor(mensagem, status) { super(mensagem); this.status = status; }
}

let aoPerderIdentificacao = () => {};
export const quandoNaoIdentificado = fn => { aoPerderIdentificacao = fn; };

async function chamar(metodo, url, corpo) {
  let resp;
  try {
    resp = await fetch('/api' + url, {
      method: metodo,
      headers: corpo !== undefined ? { 'Content-Type': 'application/json' } : {},
      body: corpo !== undefined ? JSON.stringify(corpo) : undefined,
      credentials: 'same-origin',
    });
  } catch {
    throw new ErroApi('Sem conexão com o sistema. Verifique o Wi-Fi e se o computador do caixa está ligado.', 0);
  }
  if (resp.status === 401) {
    aoPerderIdentificacao();
    throw new ErroApi('Aparelho não identificado.', 401);
  }
  const texto = await resp.text();
  const dados = texto ? JSON.parse(texto) : null;
  if (!resp.ok) throw new ErroApi(dados?.erro || `Erro ${resp.status}`, resp.status);
  return dados;
}

export const api = {
  get: url => chamar('GET', url),
  post: (url, corpo = {}) => chamar('POST', url, corpo),
  put: (url, corpo) => chamar('PUT', url, corpo),
  del: url => chamar('DELETE', url),
};

/** Executa uma ação e mostra o erro como aviso, sem quebrar a tela. */
export async function tentar(acao) {
  try { return await acao(); }
  catch (e) {
    if (e.status !== 401) toast(e.message || 'Erro inesperado.', 'erro', 6000);
    return undefined;
  }
}
