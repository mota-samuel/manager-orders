using TiuDri.Domain.Services.Relogio;

namespace TiuDri.Infrastructure.Services;

/// <summary>Hora local do computador do caixa.</summary>
public class Relogio : IRelogio
{
    public DateTime Agora => DateTime.Now;
}
