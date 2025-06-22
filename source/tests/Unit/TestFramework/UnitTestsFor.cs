using Microsoft.Extensions.Logging;
using Serilog;
using Serilog.Core;
using Serilog.Extensions.Logging;
using Serilog.Sinks.InMemory;

namespace Tests.Unit.RoslynAnalyzer.TestFramework;

public abstract class UnitTestsFor<TSubject> : IDisposable
    where TSubject : class
{
#pragma warning disable IDE1006
    protected AutoMockingContainer Container;
#pragma warning restore IDE1006
    private readonly SerilogLoggerFactory _serilogLoggerFactory;

    protected UnitTestsFor()
    {
        Logger logger = new LoggerConfiguration()
            .MinimumLevel.Debug()
            .Enrich.FromLogContext()
            .WriteTo.InMemory()
            .CreateLogger();

        // Create after Logger as AutoMockingContainer depends on Logger
        _serilogLoggerFactory = new SerilogLoggerFactory(logger);
        ILogger<TSubject> microsoftLogger = _serilogLoggerFactory.CreateLogger<TSubject>();
        Container = new AutoMockingContainer(microsoftLogger);
    }

    // _systemUnderTest is the instance of the system (class) being tested (aka System Under Test or SUT).
    // It's nullable because it is not initialized immediately when the test starts.
    // Instead, it will be initialized when it's first accessed via the SUT property (see below)
    // so that, if necessary, it can be set in the test any time before it is first accessed.
    private TSubject? _systemUnderTest;

    // SUT (System Under Test) is the public property for accessing the system being tested. See http://xunitpatterns.com/SUT.html
    // The first time it's accessed, it will use the CreateSystemUnderTest method 
    // to create an instance of TSubject with automatic mocking through NSubstitute. 
    // After its first instantiation, SUT will continue to return the same instance of TSubject
    // for the lifetime of the test (it is reinitialized for each new test).
    // Note: If the creation of TSubject is too complex for the Create method to handle, 
    // you can set the SUT property directly using the setter.

    // ReSharper disable once InconsistentNaming
    public TSubject SUT
    {
        get => _systemUnderTest ??= CreateSystemUnderTest();
        set => _systemUnderTest = value;
    }

    // Creates the instance of the system under test using the auto-mocking container Get method.
    // It is called the first time the SUT property is accessed if _systemUnderTest has not been set yet.
    // The method can be overridden in the derived test classes to allow for more complex instantiation logic, 
    // such as providing certain parameters to the constructor of the subject under test or setting up specific mocks.
    protected virtual TSubject CreateSystemUnderTest()
    {
        return Container.Get<TSubject>();
    }

    public virtual void Dispose()
    {
        Container.Dispose();
        _serilogLoggerFactory.Dispose();
        InMemorySink.Instance.Dispose();        // Clears LogEvents
    }

    public TService GetMock<TService>() where TService : class
    {
        return Container.Get<TService>();
    }

    public T SetMock<T>(T valueToSet) where T : class
    {
        Container.Set<T>(valueToSet);
        return valueToSet;
    }

    public InMemorySink Logger => InMemorySink.Instance;
}
