namespace TiuDri.Domain.Services.Impressao;

/// <summary>Lista as impressoras instaladas no sistema operacional.</summary>
public interface IImpressorasDoSistema
{
    bool Disponivel { get; }
    IReadOnlyList<string> Listar();
}
