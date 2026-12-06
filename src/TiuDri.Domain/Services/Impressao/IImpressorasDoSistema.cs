namespace TiuDri.Domain.Services.Impressao;

/// <summary>Lista as impressoras instaladas no sistema operacional.</summary>
public interface IImpressorasDoSistema
{
    bool Disponivel { get; }
    IReadOnlyList<string> Listar();
    /// <summary>Portas COM disponíveis (ex.: a que o Windows cria ao parear uma impressora Bluetooth).</summary>
    IReadOnlyList<string> ListarPortasSerie();
}
