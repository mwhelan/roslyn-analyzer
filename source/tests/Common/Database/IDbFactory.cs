using RoslynAnalyzer.Infrastructure.Database;

namespace Tests.Common.RoslynAnalyzer.Database;

public interface IDbFactory
{
    AppDbContext CreateContext(bool beginTransaction = false);
    void CreateDatabase();
    void DeleteDatabase();
    void ResetData();
}
