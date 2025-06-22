﻿using Azure.Core.Pipeline;
using Microsoft.Extensions.DependencyInjection;
using ModelContextProtocol.Client;
using Tests.Common.RoslynAnalyzer.Database;

namespace Tests.Component.RoslynAnalyzer.TestFramework;

[Collection(nameof(AssemblyFixture))]
public abstract class ComponentTestsFor<TSubject> : IAsyncLifetime
    where TSubject : class
{
    private readonly IServiceScope _testScope;

    // _systemUnderTest is the instance of the system (class) being tested (aka System Under Test or SUT).
    // It's nullable because it is not initialized immediately when the test starts.
    // Instead, it will be initialized when it's first accessed via the SUT property (see below)
    // so that, if necessary, it can be set in the test any time before it is accessed.
    private TSubject? _systemUnderTest;

    // SUT (System Under Test) is the public property for accessing the system being tested. See http://xunitpatterns.com/SUT.html
    // The first time it's accessed, it will use the Create<TSubject>() method from the base TestBase class 
    // to create an instance of TSubject from the IoC container. 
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

    public AssemblyFixture TestEnvironment { get; private set; }

    public PostgresDb Db => TestEnvironment.Db;

    protected ComponentTestsFor(AssemblyFixture assemblyFixture)
    {
        TestEnvironment = assemblyFixture;
        _testScope = TestEnvironment.Api.Services.GetRequiredService<IServiceScopeFactory>().CreateScope();
    }

    protected TService Resolve<TService>() where TService : notnull
    {
        return _testScope.ServiceProvider.GetRequiredService<TService>();
    }

    public async Task InitializeAsync()
    {
        // Reset data before each test using AssemblyFixture's database
        await Db.ClearNonReferenceTables();
    }

    public Task DisposeAsync()
    {
        _testScope.Dispose();
        return Task.CompletedTask;
    }

    // Creates the instance of the system under test using the application's IoC Container
    // It is called the first time the SUT property is accessed if _systemUnderTest has not been set yet,
    // allowing the test to set it directly before this if necessary.
    // The method can be overridden in the derived test classes to allow for more complex instantiation logic, 
    // such as providing certain parameters to the constructor of the subject under test or setting up specific mocks.
    protected virtual TSubject CreateSystemUnderTest()
    {
        // Special case for HttpClient - primary use case for component tests
        if (typeof(TSubject) == typeof(HttpClient))
        {
            return TestEnvironment.Api.CreateClient() as TSubject;
        }

        // Special case for IMcpClient - MCP component tests
        if (typeof(TSubject) == typeof(IMcpClient))
        {
            return CreateMcpClient() as TSubject;
        }

        return Resolve<TSubject>();
    }

    // Creates MCP client using existing TestServer infrastructure
    private IMcpClient CreateMcpClient()
    {
        // For now, return a mock client since we need to implement the actual MCP server first
        throw new NotImplementedException("MCP client creation not yet implemented - need MCP server setup first");
    }
}
