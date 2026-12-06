using TiuDri.Domain.Entities;

namespace TiuDri.Domain.Services.UsuarioLogado;

/// <summary>Aparelho (e pessoa) que fez a requisição atual.</summary>
public interface IUsuarioLogado
{
    Dispositivo Obter();
}
