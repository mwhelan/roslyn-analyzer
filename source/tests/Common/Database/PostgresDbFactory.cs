using Microsoft.EntityFrameworkCore;
using Npgsql;
using Respawn;
using RoslynAnalyzer.Infrastructure.Database;
using Testcontainers.PostgreSql;

namespace Tests.Common.RoslynAnalyzer.Database;

/// <summary>
/// PostgreSQL database provider for integration tests
/// Creates container and Respawner, runs migrations once per test assembly
/// </summary>
public class PostgresDbFactory : IDbFactory, IAsyncDisposable
{
    private DbContextOptions<AppDbContext> _dbOptions;
    private PostgreSqlContainer? _container;
    private Respawner? _respawner;

    public string ConnectionString => _container?.GetConnectionString() ?? throw new InvalidOperationException("Container not initialized");
    
    /// <summary>
    /// Gets the external connection string for MCP server access
    /// Maps to localhost:15432 for external connections
    /// </summary>
    public string ExternalConnectionString => "postgresql://testuser:testpass@localhost:15432/testdb";

    public PostgresDbFactory()
    {
        _dbOptions = new DbContextOptionsBuilder<AppDbContext>().Options;
    }

    public async Task InitialiseAsync()
    {
        // Create and start the PostgreSQL container
        _container = new PostgreSqlBuilder()
            .WithDatabase("testdb")
            .WithUsername("testuser")
            .WithPassword("testpass")
            .Build();

        await _container.StartAsync();

        // Create connection options with actual connection string
        var optionsBuilder = new DbContextOptionsBuilder<AppDbContext>()
            .UseNpgsql(_container.GetConnectionString())
            .UseSnakeCaseNamingConvention();
        _dbOptions = optionsBuilder.Options;
    }

    public async Task CreateRespawnerAsync()
    {
        // Create Respawner after migrations have been run
        using var connection = new NpgsqlConnection(_container!.GetConnectionString());
        await connection.OpenAsync();
        _respawner = await Respawner.CreateAsync(connection, new RespawnerOptions
        {
            DbAdapter = DbAdapter.Postgres,
            TablesToIgnore = ["__EFMigrationsHistory"]
        });
    }

    public AppDbContext CreateContext(bool beginTransaction = false)
    {
        var context = new AppDbContext(_dbOptions, null!);
        if (beginTransaction)
        {
            context.Database.BeginTransaction();
        }
        return context;
    }

    public void CreateDatabase()
    {
        // Run migrations once
        using var context = new AppDbContext(_dbOptions, null!);
        context.Database.Migrate();
    }

    public void DeleteDatabase()
    {
        // Not implemented - container lifecycle managed by AssemblyFixture
    }

    public void ResetData()
    {
        ResetAsync().GetAwaiter().GetResult();
    }

    public async Task ResetAsync()
    {
        if (_respawner == null || _container == null)
        {
            throw new InvalidOperationException("Test infrastructure not initialized");
        }

        using var connection = new NpgsqlConnection(_container.GetConnectionString());
        await connection.OpenAsync();
        await _respawner.ResetAsync(connection);
    }

    public async ValueTask DisposeAsync()
    {
        if (_container != null)
        {
            await _container.DisposeAsync();
        }
    }
}
