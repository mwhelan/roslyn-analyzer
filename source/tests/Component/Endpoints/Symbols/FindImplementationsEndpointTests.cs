using System.Net;
using RoslynAnalyzer.Application.Features.Symbols.FindImplementations;
using RoslynAnalyzer.Domain.Model.Symbols;
using Tests.Common.RoslynAnalyzer.Builders.Symbols;
using Tests.Common.RoslynAnalyzer.Database;
using Tests.Component.RoslynAnalyzer.TestFramework;
using Tests.Component.RoslynAnalyzer.TestFramework.Api;

namespace Tests.Component.RoslynAnalyzer.Endpoints.Symbols;

/// <summary>
/// Component tests for FindImplementations endpoint testing complete HTTP request/response cycles
/// with real database. Tests CQRS handlers, validation, error handling, and protocol compliance.
/// </summary>
public class FindImplementationsEndpointTests : ComponentTestsFor<HttpClient>
{
    public FindImplementationsEndpointTests(AssemblyFixture assemblyFixture) : base(assemblyFixture)
    {
    }

    [Fact]
    public async Task GivenEmptyInterfaceName_WhenFindImplementations_ThenShouldReturn400BadRequest()
    {
        // When
        var response = await SUT.GetAsync("symbols/implementations?interfaceName=&includeAbstractClasses=true");

        // Then
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task GivenNonExistentInterface_WhenFindImplementations_ThenShouldReturn404NotFound()
    {
        // When
        var response = await SUT.GetAsync("symbols/implementations?interfaceName=INonExistentInterface&includeAbstractClasses=true");

        // Then
        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task GivenInterfaceWithImplementations_WhenFindImplementations_ThenShouldReturnImplementations()
    {
        // Given
        var interfaceSymbol = new SymbolIndexBuilder()
            .Set(x => x.SymbolName, "ITestInterface")
            .Set(x => x.Kind, SymbolKind.Interface)
            .Set(x => x.FullyQualifiedName, "Test.Namespace.ITestInterface")
            .Set(x => x.DeclarationFile, "ITestInterface.cs")
            .Persist();

        var concreteClass1 = new SymbolIndexBuilder()
            .AsClass("ConcreteClass1")
            .Persist();

        var concreteClass2 = new SymbolIndexBuilder()
            .AsClass("ConcreteClass2")
            .Persist();

        var abstractClass = new SymbolIndexBuilder()
            .AsClass("AbstractClass")
            .Set(x => x.Kind, SymbolKind.Class)
            .Set(x => x.SymbolName, "AbstractClass")
            .Persist();

        // ConcreteClass1 implements ITestInterface
        new TypeHierarchyBuilder()
            .AsInterfaceImplementation(interfaceSymbol.Id, concreteClass1.Id)
            .Persist();

        // ConcreteClass2 implements ITestInterface
        new TypeHierarchyBuilder()
            .AsInterfaceImplementation(interfaceSymbol.Id, concreteClass2.Id)
            .Persist();

        // AbstractClass implements ITestInterface
        new TypeHierarchyBuilder()
            .AsInterfaceImplementation(interfaceSymbol.Id, abstractClass.Id)
            .Persist();

        // When
        var response = await SUT.Get<FindImplementationsResponse>("symbols/implementations?interfaceName=ITestInterface&includeAbstractClasses=true");

        // Then
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        response.Data.Should().NotBeNull();
        response.Data.Interface.Name.Should().Be("ITestInterface");
        response.Data.TotalCount.Should().Be(3);

        response.Data.Implementations.Should().HaveCount(3);
        var implementationNames = response.Data.Implementations.Select(i => i.Name).ToArray();
        implementationNames.Should().Contain("ConcreteClass1");
        implementationNames.Should().Contain("ConcreteClass2");
        implementationNames.Should().Contain("AbstractClass");
    }

    [Fact]
    public async Task GivenExcludeAbstractClasses_WhenFindImplementations_ThenShouldReturnOnlyConcreteClasses()
    {
        // Given
        var interfaceSymbol = new SymbolIndexBuilder()
            .Set(x => x.SymbolName, "ITestInterface")
            .Set(x => x.Kind, SymbolKind.Interface)
            .Set(x => x.FullyQualifiedName, "Test.Namespace.ITestInterface")
            .Set(x => x.DeclarationFile, "ITestInterface.cs")
            .Persist();

        var concreteClass = new SymbolIndexBuilder()
            .AsClass("ConcreteClass")
            .Persist();

        var abstractClass = new SymbolIndexBuilder()
            .AsClass("AbstractClass")
            .Set(x => x.Kind, SymbolKind.Class)
            .Set(x => x.SymbolName, "AbstractClass")
            .Persist();

        // ConcreteClass implements ITestInterface
        new TypeHierarchyBuilder()
            .AsInterfaceImplementation(interfaceSymbol.Id, concreteClass.Id)
            .Persist();

        // AbstractClass implements ITestInterface
        new TypeHierarchyBuilder()
            .AsInterfaceImplementation(interfaceSymbol.Id, abstractClass.Id)
            .Persist();

        // When
        var response = await SUT.Get<FindImplementationsResponse>("symbols/implementations?interfaceName=ITestInterface&includeAbstractClasses=false");

        // Then
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        response.Data.Should().NotBeNull();
        response.Data.TotalCount.Should().Be(1);
        response.Data.Implementations.Should().HaveCount(1);
        response.Data.Implementations[0].Name.Should().Be("ConcreteClass");
    }

    [Fact]
    public async Task GivenInterfaceWithNoImplementations_WhenFindImplementations_ThenShouldReturnEmptyList()
    {
        // Given
        new SymbolIndexBuilder()
            .Set(x => x.SymbolName, "ITestInterface")
            .Set(x => x.Kind, SymbolKind.Interface)
            .Set(x => x.FullyQualifiedName, "Test.Namespace.ITestInterface")
            .Set(x => x.DeclarationFile, "ITestInterface.cs")
            .Persist();

        // When
        var response = await SUT.Get<FindImplementationsResponse>("symbols/implementations?interfaceName=ITestInterface&includeAbstractClasses=true");

        // Then
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        response.Data.Should().NotBeNull();
        response.Data.Interface.Name.Should().Be("ITestInterface");
        response.Data.TotalCount.Should().Be(0);
        response.Data.Implementations.Should().BeEmpty();
    }

    [Fact]
    public async Task GivenAbstractClassAsInterface_WhenFindImplementations_ThenShouldReturnImplementations()
    {
        // Given
        var abstractClass = new SymbolIndexBuilder()
            .AsClass("AbstractBaseClass")
            .Set(x => x.Kind, SymbolKind.Class)
            .Set(x => x.SymbolName, "AbstractBaseClass")
            .Persist();

        var concreteClass = new SymbolIndexBuilder()
            .AsClass("ConcreteImplementation")
            .Persist();

        // ConcreteClass inherits from AbstractBaseClass
        new TypeHierarchyBuilder()
            .AsDirectInheritance(abstractClass.Id, concreteClass.Id)
            .Persist();

        // When
        var response = await SUT.Get<FindImplementationsResponse>("symbols/implementations?interfaceName=AbstractBaseClass&includeAbstractClasses=false");

        // Then
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        response.Data.Should().NotBeNull();
        response.Data.Interface.Name.Should().Be("AbstractBaseClass");
        response.Data.TotalCount.Should().Be(1);
        response.Data.Implementations.Should().HaveCount(1);
        response.Data.Implementations[0].Name.Should().Be("ConcreteImplementation");
    }
}
