using System.Net;
using RoslynAnalyzer.Application.Features.Symbols.FindReferences;
using RoslynAnalyzer.Domain.Model.Symbols;
using Tests.Common.RoslynAnalyzer.Builders.Symbols;
using Tests.Common.RoslynAnalyzer.Database;
using Tests.Component.RoslynAnalyzer.TestFramework;
using Tests.Component.RoslynAnalyzer.TestFramework.Api;

namespace Tests.Component.RoslynAnalyzer.Endpoints.Symbols;

/// <summary>
/// Component tests for FindReferences endpoint testing complete HTTP request/response cycles
/// with real database. Tests CQRS handlers, validation, error handling, and protocol compliance.
/// </summary>
public class FindReferencesEndpointTests(AssemblyFixture assemblyFixture)
    : ComponentTestsFor<HttpClient>(assemblyFixture)
{
    [Fact]
    public async Task GivenEmptySymbolName_WhenGetFindReferences_ThenShouldReturn400BadRequest()
    {
        // When
        var response = await SUT.Get<FindReferencesResponse>("symbols/references?symbolName=");

        // Then
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task GivenWhitespaceSymbolName_WhenGetFindReferences_ThenShouldReturn400BadRequest()
    {
        // When
        var response = await SUT.Get<FindReferencesResponse>("symbols/references?symbolName=%20%20%20"); // URL encoded spaces

        // Then
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task GivenNonExistentSymbol_WhenGetFindReferences_ThenShouldReturn200WithEmptyResults()
    {
        // When
        var response = await SUT.Get<FindReferencesResponse>("symbols/references?symbolName=NonExistentSymbol");

        // Then
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        response.Data.References.Should().BeEmpty();
        response.Data.TotalCount.Should().Be(0);
    }

    [Fact]
    public async Task GivenSymbolWithReferences_WhenGetFindReferences_ThenShouldReturn200WithResults()
    {
        // Given
        var symbolIndex = new SymbolIndexBuilder()
            .AsClass("CustomerService")
            .Persist();

        new SymbolReferenceBuilder()
            .AsMethodCall(symbolIndex.Id, "CustomerController.cs", "var service = new CustomerService();", 25, 15)
            .Persist();

        new SymbolReferenceBuilder()
            .AsMethodCall(symbolIndex.Id, "OrderController.cs", "CustomerService.GetAll()", 42, 8)
            .Persist();

        // When
        var response = await SUT.Get<FindReferencesResponse>("symbols/references?symbolName=CustomerService");

        // Then
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        response.Data.TotalCount.Should().Be(2);
        response.Data.References.Should().HaveCount(2);

        // Verify first reference (ordered by FilePath)
        var firstRef = response.Data.References[0];
        firstRef.FilePath.Should().Be("CustomerController.cs");
        firstRef.Line.Should().Be(25);
        firstRef.Column.Should().Be(15);
        firstRef.CodeSnippet.Should().Be("var service = new CustomerService();");
        firstRef.UsageKind.Should().Be("Call");

        // Verify second reference
        var secondRef = response.Data.References[1];
        secondRef.FilePath.Should().Be("OrderController.cs");
        secondRef.Line.Should().Be(42);
        secondRef.Column.Should().Be(8);
        secondRef.CodeSnippet.Should().Be("CustomerService.GetAll()");
        secondRef.UsageKind.Should().Be("Call");
    }

    [Fact]
    public async Task GivenSymbolKindFilter_WhenGetFindReferences_ThenShouldFilterByKind()
    {
        // Given
        var classSymbol = new SymbolIndexBuilder()
            .Set(x => x.SymbolName, "Customer")
            .Set(x => x.Kind, SymbolKind.Class)
            .Persist();

        var methodSymbol = new SymbolIndexBuilder()
            .Set(x => x.SymbolName, "Customer")
            .Set(x => x.Kind, SymbolKind.Method)
            .Persist();

        new SymbolReferenceBuilder()
            .ForSymbol(classSymbol.Id)
            .InFile("ClassUsage.cs")
            .Persist();

        new SymbolReferenceBuilder()
            .ForSymbol(methodSymbol.Id)
            .InFile("MethodUsage.cs")
            .Persist();

        // When
        var response = await SUT.Get<FindReferencesResponse>("symbols/references?symbolName=Customer&symbolKind=Class");

        // Then
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        response.Data.Should().NotBeNull();
        response.Data.TotalCount.Should().Be(1);
        response.Data.References.Should().HaveCount(1);
        response.Data.References[0].FilePath.Should().Be("ClassUsage.cs");
    }

    [Fact]
    public async Task GivenProjectScopeFilter_WhenGetFindReferences_ThenShouldFilterByProjectScope()
    {
        // Given
        var symbolInProject1 = new SymbolIndexBuilder()
            .AsClass("SharedClass")
            .InProject("Project1")
            .Persist();

        var symbolInProject2 = new SymbolIndexBuilder()
            .AsClass("SharedClass")
            .InProject("Project2")
            .Persist();

        new SymbolReferenceBuilder()
            .ForSymbol(symbolInProject1.Id)
            .InFile("Project1/Usage.cs")
            .Persist();

        new SymbolReferenceBuilder()
            .ForSymbol(symbolInProject2.Id)
            .InFile("Project2/Usage.cs")
            .Persist();

        // When
        var response = await SUT.Get<FindReferencesResponse>("symbols/references?symbolName=SharedClass&projectScope=Project1");

        // Then
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        response.Data.TotalCount.Should().Be(1);
        response.Data.References.Should().HaveCount(1);
        response.Data.References[0].FilePath.Should().Be("Project1/Usage.cs");
    }

    [Fact]
    public async Task GivenInvalidSymbolKind_WhenGetFindReferences_ThenShouldReturn200WithEmptyResults()
    {
        // When
        var response = await SUT.Get<FindReferencesResponse>("symbols/references?symbolName=AnySymbol&symbolKind=InvalidKind");

        // Then
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        response.Data.TotalCount.Should().Be(0);
        response.Data.References.Should().BeEmpty();
    }
}
