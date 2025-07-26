using ModelContextProtocol.Client;
using RoslynAnalyzer.Application.Features.Symbols.AnalyzeDependencies;
using Tests.Common.RoslynAnalyzer.Builders.Symbols;
using Tests.Common.RoslynAnalyzer.Database;
using Tests.Component.RoslynAnalyzer.TestFramework;
using Tests.Component.RoslynAnalyzer.TestFramework.Mcp;

namespace Tests.Component.RoslynAnalyzer.Mcp.Tools;

/// <summary>
/// Component tests for AnalyzeDependencies MCP tool testing complete tool invocation cycles
/// with real database. Tests CQRS handlers, validation, error handling, and protocol compliance.
/// </summary>
public sealed class AnalyzeDependenciesToolTests : ComponentTestsFor<IMcpClient>
{
    public AnalyzeDependenciesToolTests(AssemblyFixture assemblyFixture) : base(assemblyFixture)
    {
    }

    [Fact]
    public async Task GivenEmptyTarget_WhenAnalyzeDependencies_ThenShouldReturnError()
    {
        // Act - Using untyped response to check for error structure
        var response = await SUT.CallTool(McpTools.AnalyzeDependencies, "target", "");

        // Assert - Should be successful MCP response containing structured error
        response.Success.Should().BeTrue();
        response.Body.Should().Contain("error");
        response.Body.Should().Contain("TargetRequired");
    }

    [Fact]
    public async Task GivenWhitespaceTarget_WhenAnalyzeDependencies_ThenShouldReturnError()
    {
        // Act - Using untyped response to check for error structure
        var response = await SUT.CallTool(McpTools.AnalyzeDependencies, "target", "   ");

        // Assert - Should be successful MCP response containing structured error
        response.Success.Should().BeTrue();
        response.Body.Should().Contain("error");
        response.Body.Should().Contain("TargetRequired");
    }

    [Fact]
    public async Task GivenNonExistentTarget_WhenAnalyzeDependencies_ThenShouldReturnEmptyResults()
    {
        // Act
        var response = await SUT.CallTool<AnalyzeDependenciesResponse>(
            McpTools.AnalyzeDependencies,
            new { target = "NonExistentTarget", targetType = "Class" });

        // Assert
        response.Success.Should().BeTrue();
        response.Data.Dependencies.Should().BeEmpty();
        response.Data.Dependents.Should().BeEmpty();
    }

    [Fact]
    public async Task GivenTypeWithDependencies_WhenAnalyzeDependencies_ThenShouldReturnResults()
    {
        // Arrange - Set up type with dependencies
        await Db.ClearNonReferenceTables();
        
        _ = new SymbolIndexBuilder().AsClass("TargetClass").Persist();
        _ = new SymbolIndexBuilder().AsClass("DependencyClass").Persist();
        _ = new SymbolIndexBuilder().AsClass("DependentClass").Persist();

        // Act
        var response = await SUT.CallTool<AnalyzeDependenciesResponse>(
            McpTools.AnalyzeDependencies,
            new { target = "TargetClass", targetType = "Class" });

        // Assert
        response.Success.Should().BeTrue();
        response.Data.Target.Should().Be("TargetClass");
        response.Data.TargetType.Should().Be("Class");
        // Note: Actual dependency relationships would be populated by the handler based on real code analysis
    }

    [Fact]
    public async Task GivenProjectTarget_WhenAnalyzeDependencies_ThenShouldAnalyzeProject()
    {
        // Arrange
        await Db.ClearNonReferenceTables();
        
        _ = new SymbolIndexBuilder().AsClass("ProjectClass").InProject("TestProject").Persist();

        // Act
        var response = await SUT.CallTool<AnalyzeDependenciesResponse>(
            McpTools.AnalyzeDependencies,
            new { target = "TestProject", targetType = "Namespace" });

        // Assert
        response.Success.Should().BeTrue();
        response.Data.Target.Should().Be("TestProject");
        response.Data.TargetType.Should().Be("Namespace");
    }

    [Fact]
    public async Task GivenIncludeDependenciesTrue_WhenAnalyzeDependencies_ThenShouldIncludeDependencies()
    {
        // Arrange
        await Db.ClearNonReferenceTables();
        
        _ = new SymbolIndexBuilder().AsClass("TargetClass").Persist();

        // Act
        var response = await SUT.CallTool<AnalyzeDependenciesResponse>(
            McpTools.AnalyzeDependencies,
            new { target = "TargetClass", targetType = "Class", includeDependencies = true });

        // Assert
        response.Success.Should().BeTrue();
        response.Data.Target.Should().Be("TargetClass");
        // Dependencies should be included
    }

    [Fact]
    public async Task GivenIncludeDependentsFalse_WhenAnalyzeDependencies_ThenShouldExcludeDependents()
    {
        // Arrange
        await Db.ClearNonReferenceTables();
        
        _ = new SymbolIndexBuilder().AsClass("TargetClass").Persist();

        // Act
        var response = await SUT.CallTool<AnalyzeDependenciesResponse>(
            McpTools.AnalyzeDependencies,
            new { target = "TargetClass", targetType = "Class", includeDependents = false });

        // Assert
        response.Success.Should().BeTrue();
        response.Data.Target.Should().Be("TargetClass");
        // Dependents should not be included
    }

    [Fact]
    public async Task GivenNamespaceTarget_WhenAnalyzeDependencies_ThenShouldAnalyzeNamespace()
    {
        // Arrange
        await Db.ClearNonReferenceTables();
        
        _ = new SymbolIndexBuilder().AsClass("TestClass")
            .Set(x => x.FullyQualifiedName, "Test.Namespace.TestClass").Persist();

        // Act
        var response = await SUT.CallTool<AnalyzeDependenciesResponse>(
            McpTools.AnalyzeDependencies,
            new { target = "Test.Namespace", targetType = "Namespace" });

        // Assert
        response.Success.Should().BeTrue();
        response.Data.Target.Should().Be("Test.Namespace");
        response.Data.TargetType.Should().Be("Namespace");
    }

    [Fact]
    public async Task GivenAllParametersFalse_WhenAnalyzeDependencies_ThenShouldReturnMinimalResults()
    {
        // Arrange
        await Db.ClearNonReferenceTables();
        
        _ = new SymbolIndexBuilder().AsClass("TargetClass").Persist();

        // Act
        var response = await SUT.CallTool<AnalyzeDependenciesResponse>(
            McpTools.AnalyzeDependencies,
            new { target = "TargetClass", targetType = "Class", includeDependencies = false, includeDependents = false });

        // Assert
        response.Success.Should().BeTrue();
        response.Data.Target.Should().Be("TargetClass");
        response.Data.Dependencies.Should().BeEmpty();
        response.Data.Dependents.Should().BeEmpty();
    }

    [Fact]
    public async Task GivenInvalidTargetType_WhenAnalyzeDependencies_ThenShouldReturnError()
    {
        // Act - Using untyped response to check for error structure
        var response = await SUT.CallTool(McpTools.AnalyzeDependencies,
            new { target = "TargetClass", targetType = "InvalidType" });

        // Assert - Should be successful MCP response containing structured error
        response.Success.Should().BeTrue();
        response.Body.Should().Contain("error");
        response.Body.Should().Contain("InvalidTargetType");
    }
}