namespace TiuDri.Domain.Repositories;

/// <summary>Grava de uma vez todas as mudanças feitas pelos repositórios.</summary>
public interface IUnitOfWork
{
    Task Commit();
}
