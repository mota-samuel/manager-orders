using TiuDri.Domain.Entities;

namespace TiuDri.Domain.Services.UsuarioLogado;

/// <summary>Aparelho (e pessoa) que fez a requisição atual.</summary>
public interface IUsuarioLogado
{
    Dispositivo Obter();

    /// <summary>A requisição veio do próprio computador do sistema (o caixa).</summary>
    bool Local { get; }

    /// <summary>Pode usar as telas de gerência: é o computador do sistema ou um aparelho de nível gerente.</summary>
    bool Gerente { get; }

    /// <summary>Pode receber e fechar conta: nível caixa ou gerente (o computador do sistema sempre pode).</summary>
    bool Caixa { get; }
}
