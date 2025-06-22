using System.Net;
using RoslynAnalyzer.Application.Features.Symbols.GetCallGraph;
using Tests.Common.RoslynAnalyzer.Builders.Symbols;
using Tests.Common.RoslynAnalyzer.Database;
using Tests.Component.RoslynAnalyzer.TestFramework;
using Tests.Component.RoslynAnalyzer.TestFramework.Api;

namespace Tests.Component.RoslynAnalyzer.Endpoints.Symbols;

/// <summary>
/// Component tests for GetCallGraph endpoint testing complete HTTP request/response cycles
/// with real database. Tests CQRS handlers, validation, error handling, and protocol compliance.
/// </summary>
public class GetCallGraphEndpointTests : ComponentTestsFor<HttpClient>
{
    public GetCallGraphEndpointTests(AssemblyFixture assemblyFixture) : base(assemblyFixture)
    {
    }

    [Fact]
    public async Task GivenEmptyMethodName_WhenGetCallGraph_ThenShouldReturn400BadRequest()
    {
        // When
        var response = await SUT.Get<GetCallGraphResponse>("symbols/callgraph?methodName=");

        // Then
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task GivenInvalidMaxDepth_WhenGetCallGraph_ThenShouldReturn400BadRequest()
    {
        // When
        var response = await SUT.Get<GetCallGraphResponse>("symbols/callgraph?methodName=TestMethod&maxDepth=0");

        // Then
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task GivenNonExistentMethod_WhenGetCallGraph_ThenShouldReturn404NotFound()
    {
        // When
        var response = await SUT.Get<GetCallGraphResponse>("symbols/callgraph?methodName=NonExistentMethod&maxDepth=10");

        // Then
        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task GivenMethodWithCallRelations_WhenGetCallGraph_ThenShouldReturnCallGraph()
    {
        // Given
        var callerMethod = new SymbolIndexBuilder()
            .AsMethod("CallerMethod")
            .Persist();

        var targetMethod = new SymbolIndexBuilder()
            .AsMethod("TargetMethod")
            .Persist();

        var calleeMethod = new SymbolIndexBuilder()
            .AsMethod("CalleeMethod")
            .Persist();

        // CallerMethod calls TargetMethod
        new MethodCallRelationBuilder()
            .FromCaller(callerMethod.Id)
            .ToCallee(targetMethod.Id)
            .Set(x => x.FilePath, "CallerFile.cs")
            .Set(x => x.Line, 10)
            .Set(x => x.Column, 5)
            .Persist();

        // TargetMethod calls CalleeMethod
        new MethodCallRelationBuilder()
            .FromCaller(targetMethod.Id)
            .ToCallee(calleeMethod.Id)
            .Set(x => x.FilePath, "TargetFile.cs")
            .Set(x => x.Line, 20)
            .Set(x => x.Column, 8)
            .Persist();

        // When
        var response = await SUT.Get<GetCallGraphResponse>("symbols/callgraph?methodName=TargetMethod&direction=Both&maxDepth=10");

        // Then
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        response.Data.Should().NotBeNull();

        // Verify target method
        response.Data.Method.Name.Should().Be("TargetMethod");

        // Verify callers
        response.Data.Callers.Should().HaveCount(1);
        response.Data.Callers[0].Name.Should().Be("CallerMethod");
        response.Data.Callers[0].CallSites.Should().HaveCount(1);
        response.Data.Callers[0].CallSites![0].FilePath.Should().Be("CallerFile.cs");

        // Verify callees
        response.Data.Callees.Should().HaveCount(1);
        response.Data.Callees[0].Name.Should().Be("CalleeMethod");
        response.Data.Callees[0].CallSites.Should().HaveCount(1);
        response.Data.Callees[0].CallSites![0].FilePath.Should().Be("TargetFile.cs");
    }

    [Fact]
    public async Task GivenDirectionCallers_WhenGetCallGraph_ThenShouldReturnOnlyCallers()
    {
        // Given
        var callerMethod = new SymbolIndexBuilder()
            .AsMethod("CallerMethod")
            .Persist();

        var targetMethod = new SymbolIndexBuilder()
            .AsMethod("TargetMethod")
            .Persist();

        var calleeMethod = new SymbolIndexBuilder()
            .AsMethod("CalleeMethod")
            .Persist();

        new MethodCallRelationBuilder()
            .FromCaller(callerMethod.Id)
            .ToCallee(targetMethod.Id)
            .Persist();

        new MethodCallRelationBuilder()
            .FromCaller(targetMethod.Id)
            .ToCallee(calleeMethod.Id)
            .Persist();

        // When
        var response = await SUT.Get<GetCallGraphResponse>("symbols/callgraph?methodName=TargetMethod&direction=Callers&maxDepth=10");

        // Then
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        response.Data.Callers.Should().HaveCount(1);
        response.Data.Callees.Should().BeEmpty();
    }
}
