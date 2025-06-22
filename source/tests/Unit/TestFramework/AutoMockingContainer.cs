using System.Collections.Concurrent;
using DryIoc;
using Microsoft.Extensions.Logging;
using NSubstitute;
using static DryIoc.ImTools.ArrayTools;

namespace Tests.Unit.RoslynAnalyzer.TestFramework;

public class AutoMockingContainer : IDisposable
{
    private readonly ConcurrentDictionary<Type, DynamicRegistration> _mockRegistrations = new();

    public IContainer Container { get; }

    public AutoMockingContainer(Microsoft.Extensions.Logging.ILogger logger)
    {
        // Create container without immediate disposal as With() might depend on the original
        // CA2000: tempContainer disposal is handled by the Container created by WithAutoMocking
#pragma warning disable CA2000
        var tempContainer = new Container();
#pragma warning restore CA2000
        Container = WithAutoMocking(tempContainer, Reuse.Singleton, logger);
    }

    public TService Get<TService>() where TService : class
    {
        return Container.Resolve<TService>();
    }

    // Based on the DryIoc documentation AutoMocking example:
    // https://github.com/dadhi/DryIoc/blob/master/docs/DryIoc.Docs/UsingInTestsWithMockingLibrary.md
    // Let's define a method to configure our container with auto-mocking of interfaces or abstract classes.
    // Optional `reuse` parameter will allow to specify a mock reuse.
    private IContainer WithAutoMocking(IContainer container, IReuse reuse, Microsoft.Extensions.Logging.ILogger logger)
    {
        return container.With(rules => rules
            .WithConcreteTypeDynamicRegistrations(reuse: Reuse.Singleton)
            .WithoutThrowOnRegisteringDisposableTransient()
            .With(FactoryMethod.ConstructorWithResolvableArguments)
            .WithDynamicRegistration((serviceType, serviceKey) =>
                {
                    // Special handling for ILogger<T>
                    if (IsLoggerType(serviceType))
                    {
                        return new[] { new DynamicRegistration(DelegateFactory.Of(_ => logger, reuse)) };
                    }

                    if (!serviceType.IsAbstract) // Mock interface or abstract class only.
                    {
                        return null;
                    }

                    if (serviceType.IsGenericTypeDefinition)
                    {
                        return null; // we cannot mock open-generic types - we need something concrete here
                    }

                    DynamicRegistration d = _mockRegistrations.GetOrAdd(serviceType,
                        type => new DynamicRegistration(
                            DelegateFactory.Of(r => Substitute.For(new[] { type }, Empty<object>()), reuse)));

                    return new[] { d };
                },
                DynamicRegistrationFlags.Service | DynamicRegistrationFlags.AsFallback));
    }

    public void Dispose()
    {
        Container.Dispose();
    }

    public T Set<T>(T valueToSet) where T : class
    {
        Container.RegisterDelegate(_ => valueToSet, Reuse.Singleton, ifAlreadyRegistered: IfAlreadyRegistered.Replace);
        return valueToSet;
    }

    private static bool IsLoggerType(Type type)
    {
        return type.IsGenericType && type.GetGenericTypeDefinition() == typeof(ILogger<>);
    }
}
