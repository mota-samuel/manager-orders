namespace TiuDri.Domain.Services.Relogio;

/// <summary>Fonte da data/hora atual (permite testar sem depender do relógio real).</summary>
public interface IRelogio
{
    DateTime Agora { get; }
}
