using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using ModelContextProtocol.Client;
using RoslynAnalyzer.Application.Abstractions.Data;
using RoslynAnalyzer.Infrastructure.Database;
using RoslynAnalyzer.McpServer;
using Serilog;
using Serilog.Core;
using Serilog.Sinks.InMemory;

namespace Tests.Component.RoslynAnalyzer.TestFramework;

// ApiFactory is responsible for configuring and creating instances of the application under test.
// It extends WebApplicationFactory, providing a way to start up the application with test-specific configurations.
public class ApiFactory : WebApplicationFactory<IApiMarker>
{
    private readonly string _connectionString;
    private readonly Action<IServiceCollection>? _servicesConfiguration;

    public ApiFactory(string connectionString, Action<IServiceCollection>? servicesConfiguration = null)
    {
        _connectionString = connectionString;
        _servicesConfiguration = servicesConfiguration;
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        // Set environment to Testing to avoid automatic migrations
        builder.UseEnvironment("Testing");
        
        // Set configuration early to ensure infrastructure services can access connection string
        builder.ConfigureAppConfiguration((context, config) =>
        {
            config.Sources.Clear();
            config.AddInMemoryCollection(new[]
            {
                new KeyValuePair<string, string?>("ConnectionStrings:Database", _connectionString),
                new KeyValuePair<string, string?>("Jwt:Secret", "test-secret-key-for-component-tests"),
                new KeyValuePair<string, string?>("Jwt:Issuer", "test-issuer"),
                new KeyValuePair<string, string?>("Jwt:Audience", "test-audience"),
                new KeyValuePair<string, string?>("Jwt:ExpirationInMinutes", "60")
            });
        });

        // Also set configuration via UseSetting to ensure it's available during service registration
        builder.UseSetting("ConnectionStrings:Database", _connectionString);

        builder.ConfigureTestServices(services =>
        {
            // Remove the production database registration if it exists
            var dbContextDescriptor = services.SingleOrDefault(d => d.ServiceType == typeof(AppDbContext));
            if (dbContextDescriptor != null)
            {
                services.Remove(dbContextDescriptor);
            }

            var appDbContextDescriptor = services.SingleOrDefault(d => d.ServiceType == typeof(IApplicationDbContext));
            if (appDbContextDescriptor != null)
            {
                services.Remove(appDbContextDescriptor);
            }

            // Add basic health checks for tests (without database dependency)
            services.AddHealthChecks();

            // Register test database context with PostgreSQL connection string
            services.AddDbContext<AppDbContext>(options =>
            {
                options.UseNpgsql(_connectionString)
                       .UseSnakeCaseNamingConvention();
            });
            
            services.AddScoped<IApplicationDbContext>(provider =>
            {
                return provider.GetRequiredService<AppDbContext>();
            });

            // Configure simple Serilog for tests
            Logger logger = new LoggerConfiguration()
                .MinimumLevel.Information()
                .Enrich.FromLogContext()
                .WriteTo.InMemory()
                .CreateLogger();

            Log.Logger = logger;

            services.AddLogging(loggingBuilder =>
            {
                loggingBuilder.ClearProviders();
                loggingBuilder.AddSerilog(logger);
            });

            services.AddSingleton(InMemorySink.Instance);

            _servicesConfiguration?.Invoke(services);
        });
    }

    public ApiFactory Customize(Action<IServiceCollection> servicesConfiguration)
    {
        return new ApiFactory(_connectionString, servicesConfiguration);
    }

    /// <summary>
    /// Creates an MCP client configured to connect to this test server via HTTP transport.
    /// Mirrors the CreateClient() pattern for HTTP clients.
    /// </summary>
    public IMcpClient CreateMcpClient()
    {
        var httpClient = CreateClient();
        var baseUri = httpClient.BaseAddress ?? throw new InvalidOperationException("TestServer base address is null");
        var sseEndpoint = new Uri(baseUri, "/sse");
        var transportOptions = new SseClientTransportOptions { Endpoint = sseEndpoint };
        var transport = new SseClientTransport(transportOptions, httpClient, ownsHttpClient: false);
        var clientTask = McpClientFactory.CreateAsync(transport);
        return clientTask.GetAwaiter().GetResult();
    }
}
