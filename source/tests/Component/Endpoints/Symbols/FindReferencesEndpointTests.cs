using System.Net;
using RoslynAnalyzer.Application.Features.Symbols.FindReferences;
using RoslynAnalyzer.Domain.Model.Symbols;
using Tests.Common.RoslynAnalyzer.Builders.Symbols;
using Tests.Common.RoslynAnalyzer.Database;
using Tests.Component.RoslynAnalyzer.TestFramework;

namespace Tests.Component.RoslynAnalyzer.Endpoints.Symbols;

/// <summary>
/// Component tests for FindReferences endpoint testing complete HTTP request/response cycles
/// with real database. Tests CQRS handlers, validation, error handling, and protocol compliance.
/// </summary>
public sealed class FindReferencesEndpointTests : ComponentTestsFor<HttpClient>
{
    public FindReferencesEndpointTests(AssemblyFixture assemblyFixture) : base(assemblyFixture)
    {
    }

    [Fact]
    public async Task GivenEmptySymbolName_WhenGetFindReferences_ThenShouldReturn400BadRequest()
    {
        // When
        var response = await SUT.Get<FindReferencesResponseDto>("symbols/references?symbolName=");

        // Then
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task GivenWhitespaceSymbolName_WhenGetFindReferences_ThenShouldReturn400BadRequest()
    {
        // When
        var response = await SUT.Get<FindReferencesResponseDto>("symbols/references?symbolName=%20%20%20"); // URL encoded spaces

        // Then
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task GivenNonExistentSymbol_WhenGetFindReferences_ThenShouldReturn200WithEmptyResults()
    {
        // When
        var response = await SUT.Get<FindReferencesResponseDto>("symbols/references?symbolName=NonExistentSymbol");

        // Then
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        response.Data.Should().NotBeNull();
        response.Data.references.Should().BeEmpty();
        response.Data.totalCount.Should().Be(0);
    }

    [Fact]
    public async Task GivenSymbolWithReferences_WhenGetFindReferences_ThenShouldReturn200WithResults()
    {
        // Given
        var symbolIndex = new SymbolIndexBuilder()
            .AsClass("CustomerService")
            .Persist();

        new SymbolReferenceBuilder()
            .ForSymbol(symbolIndex.Id)
            .Set(x => x.FilePath, "CustomerController.cs")
            .Set(x => x.Line, 25)
            .Set(x => x.Column, 15)
            .Set(x => x.CodeSnippet, "var service = new CustomerService();")
            .Set(x => x.UsageKind, ReferenceKind.Call)
            .Persist();

        new SymbolReferenceBuilder()
            .ForSymbol(symbolIndex.Id)
            .Set(x => x.FilePath, "OrderController.cs")
            .Set(x => x.Line, 42)
            .Set(x => x.Column, 8)
            .Set(x => x.CodeSnippet, "CustomerService.GetAll()")
            .Set(x => x.UsageKind, ReferenceKind.Call)
            .Persist();

        // When
        var response = await SUT.Get<FindReferencesResponseDto>("symbols/references?symbolName=CustomerService");

        // Then
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        response.Data.Should().NotBeNull();
        response.Data.totalCount.Should().Be(2);
        response.Data.references.Should().HaveCount(2);

        // Verify first reference (ordered by FilePath)
        var firstRef = response.Data.references[0];
        firstRef.filePath.Should().Be("CustomerController.cs");
        firstRef.line.Should().Be(25);
        firstRef.column.Should().Be(15);
        firstRef.codeSnippet.Should().Be("var service = new CustomerService();");
        firstRef.usageKind.Should().Be("Call");

        // Verify second reference
        var secondRef = response.Data.references[1];
        secondRef.filePath.Should().Be("OrderController.cs");
        secondRef.line.Should().Be(42);
        secondRef.column.Should().Be(8);
        secondRef.codeSnippet.Should().Be("CustomerService.GetAll()");
        secondRef.usageKind.Should().Be("Call");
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
        var response = await SUT.Get<FindReferencesResponseDto>("symbols/references?symbolName=Customer&symbolKind=Class");

        // Then
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        response.Data.Should().NotBeNull();
        response.Data.totalCount.Should().Be(1);
        response.Data.references.Should().HaveCount(1);
        response.Data.references[0].filePath.Should().Be("ClassUsage.cs");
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
        var response = await SUT.Get<FindReferencesResponseDto>("symbols/references?symbolName=SharedClass&projectScope=Project1");

        // Then
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        response.Data.Should().NotBeNull();
        response.Data.totalCount.Should().Be(1);
        response.Data.references.Should().HaveCount(1);
        response.Data.references[0].filePath.Should().Be("Project1/Usage.cs");
    }

    [Fact]
    public async Task GivenInvalidSymbolKind_WhenGetFindReferences_ThenShouldReturn200WithEmptyResults()
    {
        // When
        var response = await SUT.Get<FindReferencesResponseDto>("symbols/references?symbolName=AnySymbol&symbolKind=InvalidKind");

        // Then
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        response.Data.Should().NotBeNull();
        response.Data.totalCount.Should().Be(0);
        response.Data.references.Should().BeEmpty();
    }
}

/// <summary>
/// DTO matching the response format from the FindReferences endpoint
/// </summary>
public record FindReferencesResponseDto(
    ReferenceDto[] references,
    int totalCount
);

/// <summary>
/// DTO matching the reference format from the FindReferences endpoint
/// </summary>
public record ReferenceDto(
    string filePath,
    int line,
    int column,
    string codeSnippet,
    string usageKind
);
