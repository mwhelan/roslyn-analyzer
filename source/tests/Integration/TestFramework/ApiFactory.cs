using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Serilog;
using Serilog.Core;
using Serilog.Sinks.InMemory;
using Web.Api;

namespace Tests.Integration.RoslynAnalyzer.TestFramework;

// ApiFactory is responsible for configuring and creating instances of the application under test.
// It extends WebApplicationFactory, providing a way to start up the application with test-specific configurations.
public class ApiFactory : WebApplicationFactory<IApiMarker>
{
    private readonly Action<IServiceCollection>? _servicesConfiguration;

    public ApiFactory(Action<IServiceCollection>? servicesConfiguration = null)
    {
        _servicesConfiguration = servicesConfiguration;
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.ConfigureTestServices(services =>
        {
            //services
            //    .RemoveAll<DbContextOptions<ApplicationDbContext>>()
            //    .AddDbContext<ApplicationDbContext>(options => SqlServerDbContextOptionsExtensions.UseSqlServer(options, ConfigurationHelper.ConnectionString));

            // Configure Serilog with InMemory sink
            Logger logger = new LoggerConfiguration()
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
        return new ApiFactory(servicesConfiguration);
    }
}
