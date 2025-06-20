using Tests.Common.RoslynAnalyzer.Database;

namespace Tests.Integration.RoslynAnalyzer.TestFramework;

[CollectionDefinition(nameof(AssemblyFixture))]
public class AssemblyFixtureCollection : ICollectionFixture<AssemblyFixture> { }

/// <summary>
/// AssemblyFixture runs once for the entire test assembly to set up shared infrastructure
/// </summary>
public class AssemblyFixture : IAsyncLifetime
{
    public PostgresDbFactory DbFactory { get; private set; } = null!;
    public PostgresDb Db { get; private set; } = null!;
    public ApiFactory Api { get; private set; } = null!;

    public async Task InitializeAsync()
    {
        // Create database factory and initialize containers
        DbFactory = new PostgresDbFactory();
        await DbFactory.InitialiseAsync();

        // Create database ONCE - runs migrations  
        DbFactory.CreateDatabase();

        // Create Respawner AFTER migrations have been run
        await DbFactory.CreateRespawnerAsync();

        // Create database wrapper
        Db = new PostgresDb(DbFactory);

        // Set EntityExtensions.Db ONCE for entire test run
        EntityExtensions.Db = Db;

        // Create API factory with database connection string
        Api = new ApiFactory(DbFactory.ConnectionString);
    }

    public async Task DisposeAsync()
    {
        if (DbFactory != null)
        {
            await DbFactory.DisposeAsync();
        }
    }
}