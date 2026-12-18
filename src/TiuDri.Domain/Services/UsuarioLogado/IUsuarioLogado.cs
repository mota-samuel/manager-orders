using TiuDri.Domain.Entities;

namespace TiuDri.Domain.Services.UsuarioLogado;

/// <summary>Aparelho (e pessoa) que fez a requisição atual.</summary>
public interface IUsuarioLogado
{
    Dispositivo Obter();

    /// <summary>A requisição veio do próprio computador do sistema (o caixa).</summary>
    bool Local { get; }

    /// <summary>Pode usar as telas de gerência: entrou como pessoa de nível gerente (com PIN ou aprovação).</summary>
    bool Gerente { get; }

    /// <summary>Pode receber e fechar conta: nível caixa ou gerente (o computador do caixa sempre pode).</summary>
    bool Caixa { get; }

    /// <summary>Gerente logado no próprio computador do sistema: só ele mexe em caixa/gerente e aprova gerente.</summary>
    bool GerenteNoCaixa => Local && Gerente;
}
