using System.Net;
using RoslynAnalyzer.Application.Features.Symbols.GetTypeHierarchy;
using RoslynAnalyzer.Domain.Model.Symbols;
using Tests.Common.RoslynAnalyzer.Builders.Symbols;
using Tests.Common.RoslynAnalyzer.Database;
using Tests.Component.RoslynAnalyzer.TestFramework;
using Tests.Component.RoslynAnalyzer.TestFramework.Api;

namespace Tests.Component.RoslynAnalyzer.Endpoints.Symbols;

/// <summary>
/// Component tests for GetTypeHierarchy endpoint testing complete HTTP request/response cycles
/// with real database. Tests CQRS handlers, validation, error handling, and protocol compliance.
/// </summary>
public class GetTypeHierarchyEndpointTests : ComponentTestsFor<HttpClient>
{
    public GetTypeHierarchyEndpointTests(AssemblyFixture assemblyFixture) : base(assemblyFixture)
    {
    }

    [Fact]
    public async Task GivenEmptyTypeName_WhenGetTypeHierarchy_ThenShouldReturn400BadRequest()
    {
        // When
        var response = await SUT.GetAsync("symbols/hierarchy?typeName=&direction=Both&includeInterfaces=true");

        // Then
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task GivenInvalidDirection_WhenGetTypeHierarchy_ThenShouldReturn400BadRequest()
    {
        // When
        var response = await SUT.GetAsync("symbols/hierarchy?typeName=TestClass&direction=InvalidDirection&includeInterfaces=true");

        // Then
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task GivenNonExistentType_WhenGetTypeHierarchy_ThenShouldReturn404NotFound()
    {
        // When
        var response = await SUT.GetAsync("symbols/hierarchy?typeName=NonExistentClass&includeInterfaces=false");

        // Then
        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task GivenTypeWithHierarchy_WhenGetTypeHierarchy_ThenShouldReturnHierarchy()
    {
        // Given
        var baseClass = new SymbolIndexBuilder()
            .AsClass("BaseClass")
            .Persist();

        var targetClass = new SymbolIndexBuilder()
            .AsClass("TargetClass")
            .Persist();

        var derivedClass = new SymbolIndexBuilder()
            .AsClass("DerivedClass")
            .Persist();

        var interfaceSymbol = new SymbolIndexBuilder()
            .Set(x => x.SymbolName, "ITestInterface")
            .Set(x => x.Kind, SymbolKind.Interface)
            .Set(x => x.FullyQualifiedName, "Test.Namespace.ITestInterface")
            .Set(x => x.DeclarationFile, "ITestInterface.cs")
            .Persist();

        // BaseClass -> TargetClass inheritance
        new TypeHierarchyBuilder()
            .AsDirectInheritance(baseClass.Id, targetClass.Id)
            .Persist();

        // TargetClass -> DerivedClass inheritance
        new TypeHierarchyBuilder()
            .AsDirectInheritance(targetClass.Id, derivedClass.Id)
            .Persist();

        // TargetClass implements ITestInterface
        new TypeHierarchyBuilder()
            .AsInterfaceImplementation(interfaceSymbol.Id, targetClass.Id)
            .Persist();

        // When
        var response = await SUT.Get<GetTypeHierarchyResponse>("symbols/hierarchy?typeName=TargetClass&direction=Both&includeInterfaces=true");

        // Then
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        response.Data.Should().NotBeNull();
        response.Data.Type.Name.Should().Be("TargetClass");

        // Should have BaseClass as base type
        response.Data.BaseTypes.Should().HaveCount(1);
        response.Data.BaseTypes[0].Name.Should().Be("BaseClass");

        // Should have DerivedClass as derived type
        response.Data.DerivedTypes.Should().HaveCount(1);
        response.Data.DerivedTypes[0].Name.Should().Be("DerivedClass");

        // Should have ITestInterface as interface
        response.Data.Interfaces.Should().HaveCount(1);
        response.Data.Interfaces[0].Name.Should().Be("ITestInterface");
    }

    [Fact]
    public async Task GivenDirectionBaseTypes_WhenGetTypeHierarchy_ThenShouldReturnOnlyBaseTypes()
    {
        // Given
        var baseClass = new SymbolIndexBuilder()
            .AsClass("BaseClass")
            .Persist();

        var targetClass = new SymbolIndexBuilder()
            .AsClass("TargetClass")
            .Persist();

        var derivedClass = new SymbolIndexBuilder()
            .AsClass("DerivedClass")
            .Persist();

        new TypeHierarchyBuilder()
            .AsDirectInheritance(baseClass.Id, targetClass.Id)
            .Persist();

        new TypeHierarchyBuilder()
            .AsDirectInheritance(targetClass.Id, derivedClass.Id)
            .Persist();

        // When
        var response = await SUT.Get<GetTypeHierarchyResponse>("symbols/hierarchy?typeName=TargetClass&direction=Base&includeInterfaces=false");

        // Then
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        response.Data.BaseTypes.Should().HaveCount(1);
        response.Data.BaseTypes[0].Name.Should().Be("BaseClass");
        response.Data.DerivedTypes.Should().BeEmpty();
        response.Data.Interfaces.Should().BeEmpty();
    }

    [Fact]
    public async Task GivenDirectionDerivedTypes_WhenGetTypeHierarchy_ThenShouldReturnOnlyDerivedTypes()
    {
        // Given
        var baseClass = new SymbolIndexBuilder()
            .AsClass("BaseClass")
            .Persist();

        var targetClass = new SymbolIndexBuilder()
            .AsClass("TargetClass")
            .Persist();

        var derivedClass = new SymbolIndexBuilder()
            .AsClass("DerivedClass")
            .Persist();

        new TypeHierarchyBuilder()
            .AsDirectInheritance(baseClass.Id, targetClass.Id)
            .Persist();

        new TypeHierarchyBuilder()
            .AsDirectInheritance(targetClass.Id, derivedClass.Id)
            .Persist();

        // When
        var response = await SUT.Get<GetTypeHierarchyResponse>("symbols/hierarchy?typeName=TargetClass&direction=Derived&includeInterfaces=false");

        // Then
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        response.Data.BaseTypes.Should().BeEmpty();
        response.Data.DerivedTypes.Should().HaveCount(1);
        response.Data.DerivedTypes[0].Name.Should().Be("DerivedClass");
        response.Data.Interfaces.Should().BeEmpty();
    }
}
