using Microsoft.EntityFrameworkCore;
using RoslynAnalyzer.Infrastructure.Database;
using RoslynAnalyzer.SharedKernel;

namespace Tests.Common.RoslynAnalyzer.Database;

public interface IDb
{
    AppDbContext CreateContext(bool beginTransaction = false);
    void ExecuteDbContext(Action<AppDbContext> action);
    T ExecuteDbContext<T>(Func<AppDbContext, T> action);

    Guid Insert<T>(Entity entity) where T : Entity;
    int Insert<T>(params Entity[] entities) where T : Entity;

    void Update<T>(Entity entity) where T : Entity;
    void Update<T>(params Entity[] entities) where T : Entity;

    DbSet<T> Set<T>() where T : Entity;

    T? Find<T>(Guid id) where T : Entity;
    void Remove<T>(Entity entity) where T : Entity;
    void Remove<T>(params Entity[] entities) where T : Entity;
}
