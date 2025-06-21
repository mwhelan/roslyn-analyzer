using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using RoslynAnalyzer.Application.Symbols.InitializeIndex;
using RoslynAnalyzer.Domain.Model.Symbols;
using Tests.Integration.RoslynAnalyzer.TestFramework;

namespace Tests.Integration.RoslynAnalyzer.Symbols;

/// <summary>
/// Comprehensive integration test for InitializeIndexCommand that tests the complete pipeline:
/// FluentValidation → CommandHandler → SymbolIndexingService → Roslyn Analysis → Database Storage
/// 
/// Uses TestAssets.CustomersApi as a known, predictable codebase to validate against.
/// This single test provides extensive confidence in the entire indexing system.
/// </summary>
public sealed class InitializeIndexCommandTests : PipelineTestsFor<InitializeIndexCommand, InitializeIndexResponse, InitializeIndexCommandHandler>
{
    private readonly string _customersApiSolutionPath;

    public InitializeIndexCommandTests(AssemblyFixture assemblyFixture) : base(assemblyFixture)
    {
        // Path to our test solution - find it relative to the current directory
        var currentDir = Directory.GetCurrentDirectory();
        var rootDir = FindRoslynAnalyzerRoot(currentDir);
        _customersApiSolutionPath = Path.Combine(
            rootDir, 
            "tests", 
            "TestAssets.CustomersApi", 
            "TestAssets.CustomersApi.sln");
    }

    private static string FindRoslynAnalyzerRoot(string startPath)
    {
        var current = new DirectoryInfo(startPath);
        while (current != null)
        {
            if (current.Name == "RoslynAnalyzer" && 
                Directory.Exists(Path.Combine(current.FullName, "source")))
            {
                return Path.Combine(current.FullName, "source");
            }
            current = current.Parent;
        }
        throw new InvalidOperationException("Could not find RoslynAnalyzer root directory");
    }

    [Fact]
    public async Task GivenValidCustomersApiSolution_WhenInitializeIndexAsync_ThenShouldIndexAllExpectedSymbols()
    {
        // Given - TestAssets.CustomersApi solution exists and is valid
        File.Exists(_customersApiSolutionPath).Should().BeTrue("TestAssets.CustomersApi solution should exist");
        
        var command = new InitializeIndexCommand(_customersApiSolutionPath);

        // When - Execute the complete pipeline
        var result = await SUT.Handle(command);

        // Then - Command should succeed
        result.IsSuccess.Should().BeTrue($"Indexing should succeed. Error: {result.Error}");
        result.Value.Should().NotBeNull();
        result.Value.Success.Should().BeTrue();
        result.Value.ErrorMessage.Should().BeNullOrEmpty();
        result.Value.Duration.Should().BeGreaterThan(TimeSpan.Zero);

        // Verify indexing state was created
        using var context = Db.CreateContext();
        var indexingState = await context.IndexingStates
            .OrderByDescending(s => s.LastUpdated)
            .FirstOrDefaultAsync();
        
        indexingState.Should().NotBeNull();
        indexingState!.Status.Should().Be(IndexingStatus.Completed);
        indexingState.SolutionPath.Should().Be(_customersApiSolutionPath);

        // Verify we have indexed the expected symbols
        await AssertExpectedClasses();
        await AssertExpectedMethods();
        await AssertExpectedProperties();
        await AssertExpectedInterfaces();
        await AssertMethodCallRelationships();
        await AssertTypeHierarchyRelationships();
        await AssertSymbolReferences();

        // Verify overall counts are reasonable for the CustomerApi project
        result.Value.SymbolsIndexed.Should().BeGreaterThan(20, "Should index multiple classes, methods, properties");
        result.Value.ReferencesIndexed.Should().BeGreaterThan(10, "Should track symbol references within project scope");
        result.Value.RelationshipsIndexed.Should().BeGreaterThan(5, "Should track method calls and inheritance");
    }

    [Fact]
    public async Task GivenInvalidSolutionPath_WhenInitializeIndexAsync_ThenShouldFailValidation()
    {
        // Given - Invalid solution path
        var command = new InitializeIndexCommand("nonexistent-solution.sln");

        // When - Execute the pipeline
        var result = await SUT.Handle(command);

        // Then - Should fail validation before reaching handler
        result.IsFailure.Should().BeTrue();
        result.Error.Should().NotBeNull();
        result.Error.Code.Should().Contain("Validation");
    }

    [Fact]
    public async Task GivenEmptySolutionPath_WhenInitializeIndexAsync_ThenShouldFailValidation()
    {
        // Given - Empty solution path
        var command = new InitializeIndexCommand("");

        // When - Execute the pipeline
        var result = await SUT.Handle(command);

        // Then - Should fail validation
        result.IsFailure.Should().BeTrue();
        result.Error.Should().NotBeNull();
        result.Error.Code.Should().Contain("Validation");
    }

    #region Private Assertion Methods

    private async Task AssertExpectedClasses()
    {
        using var context = Db.CreateContext();
        var classes = await context.SymbolIndexes
            .Where(s => s.Kind == SymbolKind.Class)
            .ToListAsync();

        // Should find key classes from TestAssets.CustomersApi
        classes.Should().Contain(c => c.SymbolName == "CustomerController");
        classes.Should().Contain(c => c.SymbolName == "CustomerService"); 
        classes.Should().Contain(c => c.SymbolName == "Customer");
        classes.Should().Contain(c => c.SymbolName == "CustomerRepository");
        classes.Should().Contain(c => c.SymbolName == "GitHubService");
        
        // Should have minimum expected count
        classes.Should().HaveCountGreaterOrEqualTo(8, "Should find all major classes");

        // Verify fully qualified names are correct
        var customerController = classes.First(c => c.SymbolName == "CustomerController");
        customerController.FullyQualifiedName.Should().Be("TestAssets.CustomersApi.Controllers.CustomerController");
        customerController.DeclarationFile.Should().Contain("CustomerController.cs");
        customerController.DeclarationLine.Should().BeGreaterThan(0);
    }

    private async Task AssertExpectedMethods()
    {
        using var context = Db.CreateContext();
        var methods = await context.SymbolIndexes
            .Where(s => s.Kind == SymbolKind.Method)
            .ToListAsync();

        // Should find key methods from CustomerController
        methods.Should().Contain(m => m.SymbolName == "Create");
        methods.Should().Contain(m => m.SymbolName == "Get");
        methods.Should().Contain(m => m.SymbolName == "GetAll");
        methods.Should().Contain(m => m.SymbolName == "Update");
        methods.Should().Contain(m => m.SymbolName == "Delete");

        // Should find methods from CustomerService
        methods.Should().Contain(m => m.SymbolName == "CreateAsync");
        methods.Should().Contain(m => m.SymbolName == "GetAsync");
        methods.Should().Contain(m => m.SymbolName == "UpdateAsync");
        methods.Should().Contain(m => m.SymbolName == "DeleteAsync");

        methods.Should().HaveCountGreaterOrEqualTo(15, "Should find multiple methods across classes");
    }

    private async Task AssertExpectedProperties()
    {
        using var context = Db.CreateContext();
        var properties = await context.SymbolIndexes
            .Where(s => s.Kind == SymbolKind.Property)
            .ToListAsync();

        // Should find properties from Customer domain entity
        properties.Should().Contain(p => p.SymbolName == "Id");
        properties.Should().Contain(p => p.SymbolName == "GitHubUsername");
        properties.Should().Contain(p => p.SymbolName == "FullName");
        properties.Should().Contain(p => p.SymbolName == "Email");
        properties.Should().Contain(p => p.SymbolName == "DateOfBirth");

        properties.Should().HaveCountGreaterOrEqualTo(10, "Should find properties across domain classes");
    }

    private async Task AssertExpectedInterfaces()
    {
        using var context = Db.CreateContext();
        var interfaces = await context.SymbolIndexes
            .Where(s => s.Kind == SymbolKind.Interface)
            .ToListAsync();

        // Should find key interfaces
        interfaces.Should().Contain(i => i.SymbolName == "ICustomerService");
        interfaces.Should().Contain(i => i.SymbolName == "ICustomerRepository");
        interfaces.Should().Contain(i => i.SymbolName == "IGitHubService");

        interfaces.Should().HaveCountGreaterOrEqualTo(3, "Should find service interfaces");
    }

    private async Task AssertMethodCallRelationships()
    {
        using var context = Db.CreateContext();
        var methodCalls = await context.MethodCallRelations.ToListAsync();

        methodCalls.Should().NotBeEmpty("Should track method call relationships");
        
        // Should track calls from controller to service
        // (Note: specific assertions would require linking symbols by their deterministic GUIDs)
        methodCalls.Should().HaveCountGreaterOrEqualTo(5, "Should track multiple method calls");
    }

    private async Task AssertTypeHierarchyRelationships()
    {
        using var context = Db.CreateContext();
        var typeHierarchies = await context.TypeHierarchies.ToListAsync();

        // Should track inheritance relationships within the project scope
        typeHierarchies.Should().NotBeEmpty("Should track internal inheritance relationships");
        
        // Note: We only track base class relationships for internal types, not external ones like ControllerBase
        // External types (from NuGet packages, framework, etc.) are not indexed to keep the scope manageable
        
        var interfaceImplementations = typeHierarchies.Where(t => t.RelationshipKind == TypeRelationshipKind.Implementation);
        interfaceImplementations.Should().NotBeEmpty("Should find interface implementations");
        
        // Verify we have the expected interface implementations in the CustomerApi project
        interfaceImplementations.Should().HaveCountGreaterOrEqualTo(3, "Should find at least CustomerService, CustomerRepository, and GitHubService implementations");
    }

    private async Task AssertSymbolReferences()
    {
        using var context = Db.CreateContext();
        var references = await context.SymbolReferences.ToListAsync();

        references.Should().NotBeEmpty("Should track symbol references/usages");
        references.Should().HaveCountGreaterOrEqualTo(10, "Should track symbol usages across the project");

        // Should have different kinds of references
        var readReferences = references.Where(r => r.UsageKind == ReferenceKind.Read);
        var callReferences = references.Where(r => r.UsageKind == ReferenceKind.Call);
        
        readReferences.Should().NotBeEmpty("Should track read references");
        callReferences.Should().NotBeEmpty("Should track method call references");

        // Should have code snippets
        references.Should().OnlyContain(r => !string.IsNullOrWhiteSpace(r.CodeSnippet), 
            "All references should have code snippets");
    }

    #endregion
}