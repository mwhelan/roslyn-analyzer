using System.Net;
using RoslynAnalyzer.Application.Features.Symbols.AnalyzeDependencies;
using Tests.Common.RoslynAnalyzer.Builders.Symbols;
using Tests.Common.RoslynAnalyzer.Database;
using Tests.Component.RoslynAnalyzer.TestFramework;
using Tests.Component.RoslynAnalyzer.TestFramework.Api;

namespace Tests.Component.RoslynAnalyzer.Endpoints.Symbols;

/// <summary>
/// Component tests for AnalyzeDependencies endpoint testing complete HTTP request/response cycles
/// with real database. Tests CQRS handlers, validation, error handling, and protocol compliance.
/// </summary>
public class AnalyzeDependenciesEndpointTests : ComponentTestsFor<HttpClient>
{
    public AnalyzeDependenciesEndpointTests(AssemblyFixture assemblyFixture) : base(assemblyFixture)
    {
    }

    [Fact]
    public async Task GivenEmptyTarget_WhenAnalyzeDependencies_ThenShouldReturn400BadRequest()
    {
        // When
        var response = await SUT.Get<AnalyzeDependenciesResponse>("symbols/dependencies?target=&targetType=Class&includeDependents=true&includeDependencies=true");

        // Then
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task GivenInvalidTargetType_WhenAnalyzeDependencies_ThenShouldReturn400BadRequest()
    {
        // When
        var response = await SUT.Get<AnalyzeDependenciesResponse>("symbols/dependencies?target=TestClass&targetType=InvalidType&includeDependents=true&includeDependencies=true");

        // Then
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task GivenNonExistentClass_WhenAnalyzeDependencies_ThenShouldReturn404NotFound()
    {
        // When
        var response = await SUT.Get<AnalyzeDependenciesResponse>("symbols/dependencies?target=NonExistentClass&targetType=Class&includeDependents=true&includeDependencies=true");

        // Then
        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task GivenClassWithDependencies_WhenAnalyzeDependencies_ThenShouldReturnDependencies()
    {
        // Given
        var sourceClass = new SymbolIndexBuilder()
            .AsClass("SourceClass")
            .Persist();

        var targetClass = new SymbolIndexBuilder()
            .AsClass("TargetClass")
            .Persist();

        var dependentClass = new SymbolIndexBuilder()
            .AsClass("DependentClass")
            .Persist();

        // SourceClass depends on TargetClass
        new DependencyRelationBuilder()
            .WithFromSymbol(sourceClass.Id)
            .WithToSymbol(targetClass.Id)
            .WithUsageCount(5)
            .Persist();

        // DependentClass depends on SourceClass
        new DependencyRelationBuilder()
            .WithFromSymbol(dependentClass.Id)
            .WithToSymbol(sourceClass.Id)
            .WithUsageCount(3)
            .Persist();

        // When
        var response = await SUT.Get<AnalyzeDependenciesResponse>("symbols/dependencies?target=SourceClass&targetType=Class&includeDependents=true&includeDependencies=true");

        // Then
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        response.Data.Should().NotBeNull();
        response.Data.Target.Should().Be("SourceClass");
        response.Data.TargetType.Should().Be("Class");

        // Should have TargetClass as dependency
        response.Data.Dependencies.Should().HaveCount(1);
        response.Data.Dependencies[0].Name.Should().Be("TargetClass");
        response.Data.Dependencies[0].UsageCount.Should().Be(5);

        // Should have DependentClass as dependent
        response.Data.Dependents.Should().HaveCount(1);
        response.Data.Dependents[0].Name.Should().Be("DependentClass");
        response.Data.Dependents[0].UsageCount.Should().Be(3);
    }

    [Fact]
    public async Task GivenNamespaceWithSymbols_WhenAnalyzeDependencies_ThenShouldReturnNamespaceDependencies()
    {
        // Given
        var namespaceSymbol1 = new SymbolIndexBuilder()
            .AsClass("Class1")
            .Set(x => x.FullyQualifiedName, "TestNamespace.Class1")
            .Persist();

        // Second symbol in namespace (not used directly but needed for namespace structure)
        new SymbolIndexBuilder()
            .AsClass("Class2")
            .Set(x => x.FullyQualifiedName, "TestNamespace.Class2")
            .Persist();

        var externalClass = new SymbolIndexBuilder()
            .AsClass("ExternalClass")
            .Set(x => x.FullyQualifiedName, "External.ExternalClass")
            .Persist();

        // Namespace symbols depend on external class
        new DependencyRelationBuilder()
            .WithFromSymbol(namespaceSymbol1.Id)
            .WithToSymbol(externalClass.Id)
            .WithUsageCount(2)
            .Persist();

        // When
        var response = await SUT.Get<AnalyzeDependenciesResponse>("symbols/dependencies?target=TestNamespace&targetType=Namespace&includeDependents=false&includeDependencies=true");

        // Then
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        response.Data.Should().NotBeNull();
        response.Data.Target.Should().Be("TestNamespace");
        response.Data.TargetType.Should().Be("Namespace");
        response.Data.Dependencies.Should().HaveCount(1);
        response.Data.Dependencies[0].Name.Should().Be("ExternalClass");
        response.Data.Dependents.Should().BeEmpty();
    }
}
