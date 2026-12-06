using TiuDri.Domain.Entities;

namespace TiuDri.Domain.Repositories;

public interface IConfiguracaoRepository
{
    Task<Configuracao> Obter();
}
