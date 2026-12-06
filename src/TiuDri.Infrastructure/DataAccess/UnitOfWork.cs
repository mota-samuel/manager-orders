using TiuDri.Domain.Repositories;

namespace TiuDri.Infrastructure.DataAccess;

public class UnitOfWork(TiuDriDbContext db) : IUnitOfWork
{
    public Task Commit() => db.SaveChangesAsync();
}
