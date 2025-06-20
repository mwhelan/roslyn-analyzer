using Microsoft.EntityFrameworkCore;
using RoslynAnalyzer.Infrastructure.Database;
using RoslynAnalyzer.SharedKernel;

namespace Tests.Common.RoslynAnalyzer.Database;

public class PostgresDb : IDb
{
    private readonly PostgresDbFactory _dbFactory;

    public PostgresDb(PostgresDbFactory dbFactory)
    {
        _dbFactory = dbFactory;
    }

    public async Task ClearNonReferenceTables()
    {
        await _dbFactory.ResetAsync();
    }

    public AppDbContext CreateContext(bool beginTransaction = false)
    {
        return _dbFactory.CreateContext(beginTransaction);
    }

    public void ExecuteDbContext(Action<AppDbContext> action)
    {
        using var dbContext = CreateContext();
        action(dbContext);
    }

    public T ExecuteDbContext<T>(Func<AppDbContext, T> action)
    {
        using var dbContext = CreateContext();
        return action(dbContext);
    }

    public Guid Insert<T>(Entity entity) where T : Entity
    {
        return ExecuteDbContext(db =>
        {
            if (entity.Id == Guid.Empty)
            {
                entity.Id = Guid.NewGuid();
            }
            db.Set<T>().Add((T)entity);
            db.SaveChanges();
            return entity.Id;
        });
    }

    public int Insert<T>(params Entity[] entities) where T : Entity
    {
        return ExecuteDbContext(db =>
        {
            foreach (var entity in entities)
            {
                if (entity.Id == Guid.Empty)
                {
                    entity.Id = Guid.NewGuid();
                }
                db.Set<T>().Add((T)entity);
            }
            return db.SaveChanges();
        });
    }


    public void Update<T>(Entity entity) where T : Entity
    {
        ExecuteDbContext(db =>
        {
            db.Set<T>().Update((T)entity);
            db.SaveChanges();
        });
    }

    public void Update<T>(params Entity[] entities) where T : Entity
    {
        ExecuteDbContext(db =>
        {
            foreach (var entity in entities)
            {
                db.Set<T>().Update((T)entity);
                db.SaveChanges();
            }
        });
    }

    public void Remove<T>(Entity entity) where T : Entity
    {
        ExecuteDbContext(db =>
        {
            db.Set<T>().Remove((T)entity);
            db.SaveChanges();
        });
    }

    public void Remove<T>(params Entity[] entities) where T : Entity
    {
        ExecuteDbContext(db =>
        {
            db.Set<T>().RemoveRange((T[])entities);
            db.SaveChanges();
        });
    }

    public DbSet<T> Set<T>() where T : Entity
    {
        using var dbContext = CreateContext();
        return dbContext.Set<T>();
    }

    public T? Find<T>(Guid id) where T : Entity
    {
        return ExecuteDbContext(db => db.Set<T>().Find(id));
    }
}
