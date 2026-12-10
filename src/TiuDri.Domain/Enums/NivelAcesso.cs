namespace TiuDri.Domain.Enums;

/// <summary>
/// O que o aparelho pode fazer. Equipe: só a tela de pedidos. Caixa: pedidos + receber e fechar conta.
/// Gerente: tudo (histórico, cardápio, configurações). O computador do sistema é sempre gerente.
/// </summary>
public enum NivelAcesso { Equipe = 0, Caixa = 1, Gerente = 2 }
