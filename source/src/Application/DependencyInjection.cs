using FluentValidation;
using Mapster;
using Microsoft.Extensions.DependencyInjection;
using RoslynAnalyzer.Application.Abstractions.Behaviors;
using RoslynAnalyzer.Application.Abstractions.Messaging;
using RoslynAnalyzer.SharedKernel;

namespace RoslynAnalyzer.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.Scan(scan => scan.FromAssembliesOf(typeof(DependencyInjection))
            .AddHandlers(typeof(IQueryHandler<,>))
            .AddHandlers(typeof(ICommandHandler<>))
            .AddHandlers(typeof(ICommandHandler<,>)));

        services.Decorate(typeof(ICommandHandler<,>), typeof(ValidationDecorator.CommandHandler<,>));
        services.Decorate(typeof(ICommandHandler<>), typeof(ValidationDecorator.CommandBaseHandler<>));

        services.Decorate(typeof(IQueryHandler<,>), typeof(LoggingDecorator.QueryHandler<,>));
        services.Decorate(typeof(ICommandHandler<,>), typeof(LoggingDecorator.CommandHandler<,>));
        services.Decorate(typeof(ICommandHandler<>), typeof(LoggingDecorator.CommandBaseHandler<>));

        services.Scan(scan => scan.FromAssembliesOf(typeof(DependencyInjection))
            .AddClasses(classes => classes.AssignableTo(typeof(IDomainEventHandler<>)), publicOnly: false)
            .AsImplementedInterfaces()
            .WithScopedLifetime());

        services.AddValidatorsFromAssembly(typeof(DependencyInjection).Assembly, includeInternalTypes: true);

        services.AddMapster();

        return services;
    }
    
    /// <summary>
    /// Extension method to eliminate duplication in handler registration
    /// Registers handlers both as their implemented interfaces and as concrete types
    /// </summary>
    private static Scrutor.IImplementationTypeSelector AddHandlers(this Scrutor.IImplementationTypeSelector selector, Type handlerInterface)
    {
        return selector
            .AddClasses(classes => classes.AssignableTo(handlerInterface), publicOnly: false)
            .AsImplementedInterfaces()
            .AsSelf()
            .WithScopedLifetime();
    }
}
