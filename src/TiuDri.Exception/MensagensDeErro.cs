namespace TiuDri.Exception;

/// <summary>Todas as mensagens de erro do sistema num só lugar.</summary>
public static class MensagensDeErro
{
    // Geral
    public const string ERRO_DESCONHECIDO = "Erro inesperado no servidor. Tente de novo.";
    public const string APARELHO_NAO_IDENTIFICADO = "Aparelho não identificado. Informe seu nome.";

    // Aparelhos
    public const string NOME_OBRIGATORIO = "Informe o nome.";
    public const string NOME_MUITO_LONGO = "O nome deve ter no máximo {0} caracteres.";
    public const string APARELHO_NAO_ENCONTRADO = "Aparelho não encontrado.";
    public const string SO_GERENTE = "Esta tela é só para o gerente. Peça para mudar o seu nível no computador do caixa (Config. → Pessoas).";
    public const string GERENTE_SO_NO_CAIXA = "Só um gerente no computador do caixa pode mudar o nível de acesso dos aparelhos.";
    public const string SO_CAIXA = "Receber e fechar conta é só para o caixa. Peça para mudar o seu nível no computador do caixa (Config. → Pessoas).";
    public const string NIVEL_INVALIDO = "Nível de acesso inválido.";
    public const string CHAVE_PIX_INVALIDA = "Chave Pix inválida para o tipo escolhido. Celular: DDD + número; CPF: 11 números; CNPJ: 14 números.";
    public const string PIX_NOME_CIDADE_OBRIGATORIOS = "Informe o nome do recebedor e a cidade, como estão no banco.";
    public const string VALOR_PIX_INVALIDO = "O valor do Pix precisa ser maior que zero.";
    public const string PIX_NAO_CONFIGURADO = "Pix não configurado. Cadastre a chave em Config. → Pix.";
    public const string NAO_PODE_BLOQUEAR_PROPRIO_APARELHO = "Você não pode bloquear o seu próprio aparelho.";
    public const string NAO_PODE_REMOVER_PROPRIO_APARELHO = "Você não pode remover o seu próprio aparelho.";

    // Cardápio
    public const string PRECO_NEGATIVO = "O preço não pode ser negativo.";
    public const string CATEGORIA_NAO_ENCONTRADA = "Categoria não encontrada.";
    public const string CATEGORIA_OBRIGATORIA = "Escolha uma categoria.";
    public const string CATEGORIA_COM_PRODUTOS = "Esta categoria tem produtos. Mova ou exclua os produtos antes.";
    public const string PRODUTO_NAO_ENCONTRADO = "Produto não encontrado.";
    public const string PRODUTO_INATIVO = "Este produto não está ativo no cardápio.";
    public const string PRODUTO_EXCLUIDO = "O produto deste item foi excluído do cardápio; cancele o item e lance de novo.";
    public const string INGREDIENTE_NAO_ENCONTRADO = "Ingrediente não encontrado.";
    public const string ADICIONAL_NAO_ENCONTRADO = "Adicional não encontrado.";
    public const string INGREDIENTE_NAO_PERTENCE_AO_PRODUTO = "Ingrediente não pertence a este produto.";
    public const string ADICIONAL_NAO_PERMITIDO = "Adicional não disponível para este produto.";

    // Comandas
    public const string COMANDA_NAO_ENCONTRADA = "Comanda não encontrada.";
    public const string ITEM_NAO_ENCONTRADO = "Item não encontrado.";
    public const string COMANDA_NAO_ESTA_ABERTA = "A comanda não está aberta.";
    public const string COMANDA_NAO_FOI_FECHADA = "A comanda não foi fechada.";
    public const string MESA_INVALIDA = "Escolha uma mesa entre 1 e {0}.";
    public const string TIPO_COMANDA_INVALIDO = "Tipo de comanda inválido.";
    public const string FORMA_CONSUMO_INVALIDA = "Escolha comer aqui, para levar ou retirada.";
    public const string AJUSTE_TROCA_SEM_TROCA = "Ajuste de troca só vale quando o item tem ingrediente retirado e adicional incluído.";
    public const string AJUSTE_TROCA_POSITIVO = "Na troca, o lanche não pode custar mais do que com os adicionais cobrados normalmente.";
    public const string AJUSTE_TROCA_PRECO_NEGATIVO = "Com esse ajuste o item ficaria com preço negativo.";
    public const string QUANTIDADE_INVALIDA = "Quantidade deve ser entre 1 e 99.";
    public const string QUANTIDADE_INGREDIENTE_INVALIDA = "A quantidade de um ingrediente no produto deve ser entre 1 e 10.";
    public const string QUANTIDADE_ADICIONAL_INVALIDA = "Cada adicional pode ir no máximo 10 vezes no mesmo lanche.";
    public const string RETIRADA_MAIOR_QUE_O_PRODUTO = "Não dá para tirar mais unidades do ingrediente do que o lanche leva.";
    public const string ITEM_CANCELADO = "Este item foi cancelado.";
    public const string NADA_PARA_ENVIAR = "Não há itens novos para enviar.";
    public const string VALOR_DIVERSOS_OBRIGATORIO = "Informe o valor do item (maior que zero).";
    public const string QUANTIDADE_A_PAGAR_INVALIDA = "Quantidade a pagar inválida para o item.";
    public const string NADA_NA_COZINHA = "Não há itens aguardando na cozinha.";
    public const string COMANDA_CANCELADA_SEM_COZINHA = "Comanda cancelada: não há pedido para marcar como pronto.";
    public const string NADA_ENVIADO = "Nenhum item foi enviado para a cozinha ainda.";
    public const string ITENS_NAO_ENVIADOS = "Há itens que ainda não foram enviados para a cozinha. Envie ou remova antes de fechar.";

    // Fechamento
    public const string DESCONTO_OU_TAXA_NEGATIVOS = "Desconto e taxa não podem ser negativos.";
    public const string DESCONTO_MAIOR_QUE_CONTA = "O desconto não pode ser maior que a conta.";
    public const string PAGAMENTO_ZERADO = "Todos os pagamentos devem ter valor maior que zero.";
    public const string FORMA_PAGAMENTO_INVALIDA = "Forma de pagamento inválida.";
    public const string SEM_TROCO_EXCEDE_TOTAL = "Pix/cartão somam {0}, mais que o total de {1}. Só dinheiro pode gerar troco.";
    public const string FALTA_RECEBER = "Falta receber {0}.";
    public const string NENHUM_ITEM_SELECIONADO = "Selecione os itens que serão pagos.";
    public const string ITEM_JA_PAGO = "Este item já foi pago.";
    public const string ITEM_SELECIONADO_NAO_ENVIADO = "Só dá para receber itens que já foram enviados para a cozinha.";
    public const string COMANDA_COM_RECEBIMENTO_PARCIAL = "Esta comanda já tem pagamento parcial e não pode ser cancelada. Remova os itens em aberto e feche a conta.";
    public const string COMANDA_NAO_VAZIA = "Só dá para descartar comanda sem nenhum item. Use \"Cancelar comanda\".";
    public const string PESSOAS_INVALIDAS = "Divida entre 1 e 50 pessoas.";

    // Configurações
    public const string QUANTIDADE_MESAS_INVALIDA = "Quantidade de mesas deve ser entre 0 e 200.";
    public const string TAXA_SERVICO_INVALIDA = "Taxa de serviço deve ser entre 0 e 100%.";
    public const string MESA_EM_USO = "A mesa {0} tem comanda aberta. Feche ou transfira antes de reduzir as mesas.";
    public const string NOME_LOJA_OBRIGATORIO = "Informe o nome da lanchonete.";

    // Impressão
    public const string IMPRESSORA_NAO_ENCONTRADA = "Impressora não encontrada.";
    public const string IMPRESSORA_INVALIDA = "Impressora inválida.";
    public const string TIPO_IMPRESSORA_INVALIDO = "Tipo de impressora inválido.";
    public const string DESTINO_IMPRESSORA_OBRIGATORIO = "Informe para onde enviar a impressão (impressora do Windows, IP ou pasta).";
    public const string COLUNAS_INVALIDAS = "Colunas deve ser entre 20 e 80 (TM-T20X com papel de 80 mm = 48).";
    public const string COPIAS_INVALIDAS = "Cópias deve ser entre 1 e 5.";
    public const string TIPO_DOCUMENTO_INVALIDO = "Tipo de documento inválido.";

    // Pedido pelo celular
    public const string CODIGO_EQUIPE_INVALIDO = "O código da equipe deve ter de 4 a 8 números.";
    public const string CODIGO_EQUIPE_ERRADO = "Código da equipe incorreto. Peça ao responsável.";
    public const string ENDERECO_CARDAPIO_INVALIDO = "Endereço inválido. Exemplo: http://192.168.0.10:5000";
    public const string MESA_QR_INVALIDA = "Este QR Code não é mais válido. Chame um atendente.";
    public const string PEDIDO_CLIENTE_VAZIO = "Escolha pelo menos um item.";
    public const string PEDIDO_CLIENTE_GRANDE = "Pedido muito grande. Chame um atendente.";
    public const string PEDIDO_CLIENTE_QUANTIDADE = "Quantidade deve ser entre 1 e 10 por item.";
    public const string MUITOS_PEDIDOS_AGUARDANDO = "Seus pedidos anteriores ainda estão aguardando o atendente. Aguarde um instante.";
    public const string TIPO_CHAMADO_INVALIDO = "Chamado inválido.";
    public const string CHAMADO_NAO_ENCONTRADO = "Chamado não encontrado.";

    // Pessoas e acesso
    public const string PESSOA_NAO_ENCONTRADA = "Pessoa não encontrada.";
    public const string PIN_INVALIDO = "O PIN deve ter 4 números.";
    public const string PIN_OBRIGATORIO = "Caixa e gerente precisam de um PIN de 4 números para entrar sem aprovação.";
    public const string PIN_ERRADO = "PIN incorreto. Restam {0} tentativa(s).";
    public const string PIN_BLOQUEADO = "Muitas tentativas erradas. Este nome está bloqueado por alguns minutos; tente de novo mais tarde ou peça aprovação.";
    public const string TELEFONE_INVALIDO = "Telefone inválido. Use o DDD + número, ex.: (19) 99999-0000.";
    public const string PEDIDO_ACESSO_NAO_PENDENTE = "Este pedido de acesso já foi respondido ou expirou.";
    public const string SO_CAIXA_APROVA_GERENTE = "Acesso de gerente só pode ser aprovado por um gerente no computador do caixa.";
    public const string SO_GERENTE_APROVA = "Acesso de caixa só pode ser aprovado por um gerente.";
    public const string PRIMEIRO_GERENTE_SO_NO_CAIXA = "O primeiro gerente é cadastrado no computador do caixa.";
    public const string JA_EXISTE_GERENTE = "Já existe gerente cadastrado. Escolha o seu nome e digite o PIN.";
    public const string PESSOAS_CAIXA_GERENTE_SO_NO_CAIXA = "Caixa e gerente só podem ser cadastrados ou alterados por um gerente no computador do caixa.";
    public const string REGISTRO_SO_NO_CAIXA = "Escolha o seu nome na lista. Se não estiver lá, peça ao gerente para cadastrar você.";
    public const string NAO_PODE_DESATIVAR_A_SI_MESMO = "Você não pode desativar a si mesmo.";
}
