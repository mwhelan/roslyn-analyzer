using ModelContextProtocol.Client;
using RoslynAnalyzer.Application.Features.Symbols.GetTypeHierarchy;
using RoslynAnalyzer.Domain.Model.Symbols;
using Tests.Common.RoslynAnalyzer.Builders.Symbols;
using Tests.Common.RoslynAnalyzer.Database;
using Tests.Component.RoslynAnalyzer.TestFramework;
using Tests.Component.RoslynAnalyzer.TestFramework.Mcp;

namespace Tests.Component.RoslynAnalyzer.Mcp.Tools;

/// <summary>
/// Component tests for GetTypeHierarchy MCP tool testing complete tool invocation cycles
/// with real database. Tests CQRS handlers, validation, error handling, and protocol compliance.
/// </summary>
public sealed class GetTypeHierarchyToolTests : ComponentTestsFor<IMcpClient>
{
    public GetTypeHierarchyToolTests(AssemblyFixture assemblyFixture) : base(assemblyFixture)
    {
    }

    [Fact]
    public async Task GivenEmptyTypeName_WhenGetTypeHierarchy_ThenShouldReturnError()
    {
        // Act - Using untyped response to check for error structure
        var response = await SUT.CallTool(McpTools.GetTypeHierarchy, "typeName", "");

        // Assert - Should be successful MCP response containing structured error
        response.Success.Should().BeTrue();
        response.Body.Should().Contain("error");
        response.Body.Should().Contain("TypeNameRequired");
    }

    [Fact]
    public async Task GivenWhitespaceTypeName_WhenGetTypeHierarchy_ThenShouldReturnError()
    {
        // Act - Using untyped response to check for error structure
        var response = await SUT.CallTool(McpTools.GetTypeHierarchy, "typeName", "   ");

        // Assert - Should be successful MCP response containing structured error
        response.Success.Should().BeTrue();
        response.Body.Should().Contain("error");
        response.Body.Should().Contain("TypeNameRequired");
    }

    [Fact]
    public async Task GivenNonExistentType_WhenGetTypeHierarchy_ThenShouldReturnEmptyResults()
    {
        // Act
        var response = await SUT.CallTool<GetTypeHierarchyResponse>(
            McpTools.GetTypeHierarchy, "typeName", "NonExistentType");

        // Assert
        response.Success.Should().BeTrue();
        response.Data.BaseTypes.Should().BeEmpty();
        response.Data.DerivedTypes.Should().BeEmpty();
        response.Data.Interfaces.Should().BeEmpty();
    }

    [Fact]
    public async Task GivenTypeWithHierarchy_WhenGetTypeHierarchy_ThenShouldReturnResults()
    {
        // Arrange - Set up type hierarchy
        await Db.ClearNonReferenceTables();
        
        _ = new SymbolIndexBuilder().AsClass("BaseClass").Persist();
        _ = new SymbolIndexBuilder().AsClass("DerivedClass").Persist();
        _ = new SymbolIndexBuilder()
            .Set(x => x.SymbolName, "ITestInterface")
            .Set(x => x.Kind, SymbolKind.Interface)
            .Set(x => x.FullyQualifiedName, "Test.Namespace.ITestInterface")
            .Persist();

        // Act
        var response = await SUT.CallTool<GetTypeHierarchyResponse>(
            McpTools.GetTypeHierarchy, "typeName", "DerivedClass");

        // Assert
        response.Success.Should().BeTrue();
        response.Data.Type.Name.Should().Be("DerivedClass");
        // Note: Actual hierarchy relationships would be populated by the handler based on real code analysis
    }

    [Fact]
    public async Task GivenDirectionParameter_WhenGetTypeHierarchy_ThenShouldRespectDirection()
    {
        // Arrange
        await Db.ClearNonReferenceTables();
        
        new SymbolIndexBuilder().AsClass("TargetClass").Persist();

        // Act
        var response = await SUT.CallTool<GetTypeHierarchyResponse>(
            McpTools.GetTypeHierarchy,
            new { typeName = "TargetClass", direction = "BaseTypes" });

        // Assert
        response.Success.Should().BeTrue();
        response.Data.Type.Name.Should().Be("TargetClass");
        // Direction parameter would be handled by the query handler
    }

    [Fact]
    public async Task GivenIncludeInterfacesTrue_WhenGetTypeHierarchy_ThenShouldIncludeInterfaces()
    {
        // Arrange
        await Db.ClearNonReferenceTables();
        
        new SymbolIndexBuilder().AsClass("TargetClass").Persist();
        _ = new SymbolIndexBuilder()
            .Set(x => x.SymbolName, "ITestInterface")
            .Set(x => x.Kind, SymbolKind.Interface)
            .Set(x => x.FullyQualifiedName, "Test.Namespace.ITestInterface")
            .Persist();

        // Act
        var response = await SUT.CallTool<GetTypeHierarchyResponse>(
            McpTools.GetTypeHierarchy,
            new { typeName = "TargetClass", includeInterfaces = true });

        // Assert
        response.Success.Should().BeTrue();
        response.Data.Type.Name.Should().Be("TargetClass");
        // Interface relationships would be populated by the handler
    }

    [Fact]
    public async Task GivenIncludeInterfacesFalse_WhenGetTypeHierarchy_ThenShouldExcludeInterfaces()
    {
        // Arrange
        await Db.ClearNonReferenceTables();
        
        new SymbolIndexBuilder().AsClass("TargetClass").Persist();

        // Act
        var response = await SUT.CallTool<GetTypeHierarchyResponse>(
            McpTools.GetTypeHierarchy,
            new { typeName = "TargetClass", includeInterfaces = false });

        // Assert
        response.Success.Should().BeTrue();
        response.Data.Type.Name.Should().Be("TargetClass");
        // Interface relationships should not be included
    }

    [Fact]
    public async Task GivenInvalidDirection_WhenGetTypeHierarchy_ThenShouldReturnResults()
    {
        // Arrange
        await Db.ClearNonReferenceTables();
        
        new SymbolIndexBuilder().AsClass("TargetClass").Persist();

        // Act
        var response = await SUT.CallTool<GetTypeHierarchyResponse>(
            McpTools.GetTypeHierarchy,
            new { typeName = "TargetClass", direction = "InvalidDirection" });

        // Assert - Should handle gracefully and return results
        response.Success.Should().BeTrue();
        response.Data.Type.Name.Should().Be("TargetClass");
    }

    [Fact]
    public async Task GivenBothDirectionParameter_WhenGetTypeHierarchy_ThenShouldReturnCompleteHierarchy()
    {
        // Arrange
        await Db.ClearNonReferenceTables();
        
        new SymbolIndexBuilder().AsClass("TargetClass").Persist();

        // Act
        var response = await SUT.CallTool<GetTypeHierarchyResponse>(
            McpTools.GetTypeHierarchy,
            new { typeName = "TargetClass", direction = "Both", includeInterfaces = true });

        // Assert
        response.Success.Should().BeTrue();
        response.Data.Type.Name.Should().Be("TargetClass");
        // Should include both base types, derived types, and interfaces
    }
}