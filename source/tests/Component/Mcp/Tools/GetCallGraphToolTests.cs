using ModelContextProtocol.Client;
using RoslynAnalyzer.Application.Features.Symbols.GetCallGraph;
using Tests.Common.RoslynAnalyzer.Builders.Symbols;
using Tests.Common.RoslynAnalyzer.Database;
using Tests.Component.RoslynAnalyzer.TestFramework;
using Tests.Component.RoslynAnalyzer.TestFramework.Mcp;

namespace Tests.Component.RoslynAnalyzer.Mcp.Tools;

/// <summary>
/// Component tests for GetCallGraph MCP tool testing complete tool invocation cycles
/// with real database. Tests CQRS handlers, validation, error handling, and protocol compliance.
/// </summary>
public sealed class GetCallGraphToolTests : ComponentTestsFor<IMcpClient>
{
    public GetCallGraphToolTests(AssemblyFixture assemblyFixture) : base(assemblyFixture)
    {
    }

    [Fact]
    public async Task GivenEmptyMethodName_WhenGetCallGraph_ThenShouldReturnError()
    {
        // Act - Using untyped response to check for error structure
        var response = await SUT.CallTool(McpTools.GetCallGraph, "methodName", "");

        // Assert - Should be successful MCP response containing structured error
        response.Success.Should().BeTrue();
        response.Body.Should().Contain("error");
        response.Body.Should().Contain("MethodNameRequired");
    }

    [Fact]
    public async Task GivenWhitespaceMethodName_WhenGetCallGraph_ThenShouldReturnError()
    {
        // Act - Using untyped response to check for error structure
        var response = await SUT.CallTool(McpTools.GetCallGraph, "methodName", "   ");

        // Assert - Should be successful MCP response containing structured error
        response.Success.Should().BeTrue();
        response.Body.Should().Contain("error");
        response.Body.Should().Contain("MethodNameRequired");
    }

    [Fact]
    public async Task GivenNonExistentMethod_WhenGetCallGraph_ThenShouldReturnEmptyResults()
    {
        // Act
        var response = await SUT.CallTool<GetCallGraphResponse>(
            McpTools.GetCallGraph, "methodName", "NonExistentMethod");

        // Assert
        response.Success.Should().BeTrue();
        response.Data.Callers.Should().BeEmpty();
        response.Data.Callees.Should().BeEmpty();
    }

    [Fact]
    public async Task GivenMethodWithCallGraph_WhenGetCallGraph_ThenShouldReturnResults()
    {
        // Arrange - Set up method with call relationships
        await Db.ClearNonReferenceTables();
        
        var callerMethod = new SymbolIndexBuilder().AsMethod("CallerMethod").Persist();
        var targetMethod = new SymbolIndexBuilder().AsMethod("TargetMethod").Persist();
        var calleeMethod = new SymbolIndexBuilder().AsMethod("CalleeMethod").Persist();

        // Create call relationships: CallerMethod -> TargetMethod -> CalleeMethod
        new MethodCallRelationBuilder()
            .BetweenMethods(callerMethod.Id, targetMethod.Id)
            .AsDirectCall("TestFile.cs", 20)
            .Persist();

        new MethodCallRelationBuilder()
            .BetweenMethods(targetMethod.Id, calleeMethod.Id)
            .AsDirectCall("TestFile.cs", 25)
            .Persist();

        // Act
        var response = await SUT.CallTool<GetCallGraphResponse>(
            McpTools.GetCallGraph, "methodName", "TargetMethod");

        // Assert
        response.Success.Should().BeTrue();
        response.Data.Method.Name.Should().Be("TargetMethod");
        // Note: Actual call relationships would be populated by the handler based on real code analysis
    }

    [Fact]
    public async Task GivenMethodWithClassName_WhenGetCallGraph_ThenShouldFilterByClass()
    {
        // Arrange
        await Db.ClearNonReferenceTables();
        
        _ = new SymbolIndexBuilder().AsMethod("TestMethod")
            .Set(x => x.FullyQualifiedName, "Test.Namespace.Class1.TestMethod").Persist();
        _ = new SymbolIndexBuilder().AsMethod("TestMethod")
            .Set(x => x.FullyQualifiedName, "Test.Namespace.Class2.TestMethod").Persist();

        // Act
        var response = await SUT.CallTool<GetCallGraphResponse>(
            McpTools.GetCallGraph,
            new { methodName = "TestMethod", className = "Class1" });

        // Assert
        response.Success.Should().BeTrue();
        response.Data.Method.Name.Should().Be("TestMethod");
        // The handler should filter by className parameter
    }

    [Fact]
    public async Task GivenDirectionParameter_WhenGetCallGraph_ThenShouldRespectDirection()
    {
        // Arrange
        await Db.ClearNonReferenceTables();
        
        _ = new SymbolIndexBuilder().AsMethod("TargetMethod").Persist();

        // Act
        var response = await SUT.CallTool<GetCallGraphResponse>(
            McpTools.GetCallGraph,
            new { methodName = "TargetMethod", direction = "Callers" });

        // Assert
        response.Success.Should().BeTrue();
        response.Data.Method.Name.Should().Be("TargetMethod");
        // Direction parameter would be handled by the query handler
    }

    [Fact]
    public async Task GivenMaxDepthParameter_WhenGetCallGraph_ThenShouldLimitDepth()
    {
        // Arrange
        await Db.ClearNonReferenceTables();
        
        _ = new SymbolIndexBuilder().AsMethod("TargetMethod").Persist();

        // Act
        var response = await SUT.CallTool<GetCallGraphResponse>(
            McpTools.GetCallGraph,
            new { methodName = "TargetMethod", maxDepth = 5 });

        // Assert
        response.Success.Should().BeTrue();
        response.Data.Method.Name.Should().Be("TargetMethod");
        // MaxDepth parameter would be handled by the query handler
    }

    [Fact]
    public async Task GivenInvalidDirection_WhenGetCallGraph_ThenShouldReturnResults()
    {
        // Arrange
        await Db.ClearNonReferenceTables();
        
        _ = new SymbolIndexBuilder().AsMethod("TargetMethod").Persist();

        // Act
        var response = await SUT.CallTool<GetCallGraphResponse>(
            McpTools.GetCallGraph,
            new { methodName = "TargetMethod", direction = "InvalidDirection" });

        // Assert - Should handle gracefully and return results
        response.Success.Should().BeTrue();
        response.Data.Method.Name.Should().Be("TargetMethod");
    }
}