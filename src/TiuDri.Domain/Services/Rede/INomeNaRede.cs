namespace TiuDri.Domain.Services.Rede;

/// <summary>
/// Nome amigável do sistema na rede da loja (ex.: tiudri.local), para a equipe não precisar digitar o IP.
/// </summary>
public interface INomeNaRede
{
    /// <summary>Nome completo, ex.: "tiudri.local".</summary>
    string Nome { get; }

    /// <summary>Porta principal (80 = não precisa digitar porta).</summary>
    int Porta { get; }

    /// <summary>O computador está respondendo pelo nome.</summary>
    bool Respondendo { get; }

    /// <summary>Por que não está respondendo (ex.: porta 5353 bloqueada).</summary>
    string? Problema { get; }
}
