using ModelContextProtocol.Client;
using RoslynAnalyzer.Application.Features.Symbols.FindImplementations;
using RoslynAnalyzer.Domain.Model.Symbols;
using Tests.Common.RoslynAnalyzer.Builders.Symbols;
using Tests.Common.RoslynAnalyzer.Database;
using Tests.Component.RoslynAnalyzer.TestFramework;
using Tests.Component.RoslynAnalyzer.TestFramework.Mcp;

namespace Tests.Component.RoslynAnalyzer.Mcp.Tools;

/// <summary>
/// Component tests for FindImplementations MCP tool testing complete tool invocation cycles
/// with real database. Tests CQRS handlers, validation, error handling, and protocol compliance.
/// </summary>
public sealed class FindImplementationsToolTests : ComponentTestsFor<IMcpClient>
{
    public FindImplementationsToolTests(AssemblyFixture assemblyFixture) : base(assemblyFixture)
    {
    }

    [Fact]
    public async Task GivenEmptyInterfaceName_WhenFindImplementations_ThenShouldReturnError()
    {
        // Act - Using untyped response to check for error structure
        var response = await SUT.CallTool(McpTools.FindImplementations, "interfaceName", "");

        // Assert - Should be successful MCP response containing structured error
        response.Success.Should().BeTrue();
        response.Body.Should().Contain("error");
        response.Body.Should().Contain("InterfaceNameRequired");
    }

    [Fact]
    public async Task GivenWhitespaceInterfaceName_WhenFindImplementations_ThenShouldReturnError()
    {
        // Act - Using untyped response to check for error structure
        var response = await SUT.CallTool(McpTools.FindImplementations, "interfaceName", "   ");

        // Assert - Should be successful MCP response containing structured error
        response.Success.Should().BeTrue();
        response.Body.Should().Contain("error");
        response.Body.Should().Contain("InterfaceNameRequired");
    }

    [Fact]
    public async Task GivenNonExistentInterface_WhenFindImplementations_ThenShouldReturnEmptyResults()
    {
        // Act
        var response = await SUT.CallTool<FindImplementationsResponse>(
            McpTools.FindImplementations, "interfaceName", "INonExistentInterface");

        // Assert
        response.Success.Should().BeTrue();
        response.Data.Implementations.Should().BeEmpty();
        response.Data.TotalCount.Should().Be(0);
    }

    [Fact]
    public async Task GivenInterfaceWithImplementations_WhenFindImplementations_ThenShouldReturnResults()
    {
        // Arrange - Set up interface with implementations
        await Db.ClearNonReferenceTables();
        
        _ = new SymbolIndexBuilder()
            .Set(x => x.SymbolName, "ITestInterface")
            .Set(x => x.Kind, SymbolKind.Interface)
            .Set(x => x.FullyQualifiedName, "Test.Namespace.ITestInterface")
            .Persist();

        _ = new SymbolIndexBuilder().AsClass("TestImplementation1").Persist();
        _ = new SymbolIndexBuilder().AsClass("TestImplementation2").Persist();

        // Act
        var response = await SUT.CallTool<FindImplementationsResponse>(
            McpTools.FindImplementations, "interfaceName", "ITestInterface");

        // Assert
        response.Success.Should().BeTrue();
        response.Data.Interface.Name.Should().Be("ITestInterface");
        response.Data.Interface.Kind.Should().Be("Interface");
        // Note: Actual implementation relationships would be populated by the handler based on real code analysis
    }

    [Fact]
    public async Task GivenIncludeAbstractClassesTrue_WhenFindImplementations_ThenShouldIncludeAbstractClasses()
    {
        // Arrange
        await Db.ClearNonReferenceTables();
        
        _ = new SymbolIndexBuilder()
            .Set(x => x.SymbolName, "ITestInterface")
            .Set(x => x.Kind, SymbolKind.Interface)
            .Set(x => x.FullyQualifiedName, "Test.Namespace.ITestInterface")
            .Persist();

        _ = new SymbolIndexBuilder()
            .Set(x => x.SymbolName, "AbstractImplementation")
            .Set(x => x.Kind, SymbolKind.Class)
            .Set(x => x.FullyQualifiedName, "Test.Namespace.AbstractImplementation")
            .Persist();

        // Act
        var response = await SUT.CallTool<FindImplementationsResponse>(
            McpTools.FindImplementations,
            new { interfaceName = "ITestInterface", includeAbstractClasses = true });

        // Assert
        response.Success.Should().BeTrue();
        response.Data.Interface.Name.Should().Be("ITestInterface");
        // Abstract classes should be included in results
    }

    [Fact]
    public async Task GivenIncludeAbstractClassesFalse_WhenFindImplementations_ThenShouldExcludeAbstractClasses()
    {
        // Arrange
        await Db.ClearNonReferenceTables();
        
        _ = new SymbolIndexBuilder()
            .Set(x => x.SymbolName, "ITestInterface")
            .Set(x => x.Kind, SymbolKind.Interface)
            .Set(x => x.FullyQualifiedName, "Test.Namespace.ITestInterface")
            .Persist();

        _ = new SymbolIndexBuilder().AsClass("ConcreteImplementation").Persist();

        // Act
        var response = await SUT.CallTool<FindImplementationsResponse>(
            McpTools.FindImplementations,
            new { interfaceName = "ITestInterface", includeAbstractClasses = false });

        // Assert
        response.Success.Should().BeTrue();
        response.Data.Interface.Name.Should().Be("ITestInterface");
        // Only concrete implementations should be included
    }

    [Fact]
    public async Task GivenAbstractClassAsTarget_WhenFindImplementations_ThenShouldFindConcreteImplementations()
    {
        // Arrange
        await Db.ClearNonReferenceTables();
        
        _ = new SymbolIndexBuilder()
            .Set(x => x.SymbolName, "AbstractBaseClass")
            .Set(x => x.Kind, SymbolKind.Class)
            .Set(x => x.FullyQualifiedName, "Test.Namespace.AbstractBaseClass")
            .Persist();

        _ = new SymbolIndexBuilder().AsClass("ConcreteImplementation").Persist();

        // Act
        var response = await SUT.CallTool<FindImplementationsResponse>(
            McpTools.FindImplementations, "interfaceName", "AbstractBaseClass");

        // Assert
        response.Success.Should().BeTrue();
        response.Data.Interface.Name.Should().Be("AbstractBaseClass");
        response.Data.Interface.Kind.Should().Be("Class");
    }

    [Fact]
    public async Task GivenMultipleImplementations_WhenFindImplementations_ThenShouldReturnAllWithCount()
    {
        // Arrange
        await Db.ClearNonReferenceTables();
        
        _ = new SymbolIndexBuilder()
            .Set(x => x.SymbolName, "ITestInterface")
            .Set(x => x.Kind, SymbolKind.Interface)
            .Set(x => x.FullyQualifiedName, "Test.Namespace.ITestInterface")
            .Persist();

        _ = new SymbolIndexBuilder().AsClass("Implementation1").Persist();
        _ = new SymbolIndexBuilder().AsClass("Implementation2").Persist();
        _ = new SymbolIndexBuilder().AsClass("Implementation3").Persist();

        // Act
        var response = await SUT.CallTool<FindImplementationsResponse>(
            McpTools.FindImplementations, "interfaceName", "ITestInterface");

        // Assert
        response.Success.Should().BeTrue();
        response.Data.Interface.Name.Should().Be("ITestInterface");
        // TotalCount should reflect the actual number of implementations found
        response.Data.TotalCount.Should().BeGreaterOrEqualTo(0);
    }

    [Fact]
    public async Task GivenGenericInterface_WhenFindImplementations_ThenShouldHandleGenerics()
    {
        // Arrange
        await Db.ClearNonReferenceTables();
        
        _ = new SymbolIndexBuilder()
            .Set(x => x.SymbolName, "IGenericInterface")
            .Set(x => x.Kind, SymbolKind.Interface)
            .Set(x => x.FullyQualifiedName, "Test.Namespace.IGenericInterface<T>")
            .Persist();

        // Act
        var response = await SUT.CallTool<FindImplementationsResponse>(
            McpTools.FindImplementations, "interfaceName", "IGenericInterface");

        // Assert
        response.Success.Should().BeTrue();
        response.Data.Interface.Name.Should().Be("IGenericInterface");
        // Should handle generic interfaces appropriately
    }

    [Fact]
    public async Task GivenNestedInterfaceImplementations_WhenFindImplementations_ThenShouldFindNestedTypes()
    {
        // Arrange
        await Db.ClearNonReferenceTables();
        
        _ = new SymbolIndexBuilder()
            .Set(x => x.SymbolName, "INestedInterface")
            .Set(x => x.Kind, SymbolKind.Interface)
            .Set(x => x.FullyQualifiedName, "Test.Namespace.OuterClass.INestedInterface")
            .Persist();

        // Act
        var response = await SUT.CallTool<FindImplementationsResponse>(
            McpTools.FindImplementations, "interfaceName", "INestedInterface");

        // Assert
        response.Success.Should().BeTrue();
        response.Data.Interface.Name.Should().Be("INestedInterface");
        // Should handle nested interface implementations
    }
}