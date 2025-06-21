using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using RoslynAnalyzer.Application.Abstractions.Data;
using RoslynAnalyzer.Domain.Model.Symbols;
using Tests.Common.RoslynAnalyzer.Builders.Symbols;
using Tests.Integration.RoslynAnalyzer.TestFramework;

namespace Tests.Integration.RoslynAnalyzer.Symbols;

/// <summary>
/// Focused integration tests for EF Core persistence of Symbol entities.
/// Tests the database layer in isolation from the Roslyn indexing logic.
/// </summary>
public sealed class SymbolPersistenceTests : IntegrationTestsFor<IApplicationDbContext>
{
    public SymbolPersistenceTests(AssemblyFixture assemblyFixture) : base(assemblyFixture)
    {
    }

    [Fact]
    public async Task GivenSingleSymbolIndex_WhenSaveChangesAsync_ThenShouldPersistSuccessfully()
    {
        // Given
        var symbol = new SymbolIndexBuilder()
            .AsClass("TestClass")
            .InProject("test-project")
            .Set(x => x.DeclarationLine, 10)
            .Set(x => x.DeclarationColumn, 5)
            .Build();

        // When
        SUT.SymbolIndexes.Add(symbol);
        var saveResult = await SUT.SaveChangesAsync();

        // Then
        saveResult.Should().Be(1);
        
        // Verify it was persisted
        using var verifyContext = Db.CreateContext();
        var persisted = await verifyContext.SymbolIndexes
            .SingleAsync(s => s.Id == symbol.Id);
        
        persisted.Should().BeEquivalentTo(symbol, options => options
            .Excluding(s => s.References)
            .Excluding(s => s.CalledByMethods)
            .Excluding(s => s.CallsToMethods)
            .Excluding(s => s.BaseTypes)
            .Excluding(s => s.DerivedTypes)
            .Excluding(s => s.DependsOn)
            .Excluding(s => s.DependedOnBy));
    }

    [Fact]
    public async Task GivenSymbolIndexWithReferences_WhenSaveChangesAsync_ThenShouldPersistWithRelationships()
    {
        // Given
        var symbol = new SymbolIndexBuilder()
            .AsClass("TestClass")
            .Build();

        var reference1 = new SymbolReferenceBuilder()
            .ForSymbol(symbol.Id)
            .AsMethodCall("consumer1.cs", 20)
            .Build();

        var reference2 = new SymbolReferenceBuilder()
            .ForSymbol(symbol.Id)
            .AsPropertyRead("consumer2.cs", 30)
            .Build();

        // When
        SUT.SymbolIndexes.Add(symbol);
        SUT.SymbolReferences.AddRange(reference1, reference2);
        var saveResult = await SUT.SaveChangesAsync();

        // Then
        saveResult.Should().Be(3); // 1 symbol + 2 references
        
        // Verify relationships were persisted
        using var verifyContext = Db.CreateContext();
        var persistedSymbol = await verifyContext.SymbolIndexes
            .Include(s => s.References)
            .SingleAsync(s => s.Id == symbol.Id);
        
        persistedSymbol.References.Should().HaveCount(2);
        persistedSymbol.References.Should().Contain(r => r.FilePath == "consumer1.cs");
        persistedSymbol.References.Should().Contain(r => r.FilePath == "consumer2.cs");
    }

    [Fact]
    public async Task GivenMethodCallRelation_WhenSaveChangesAsync_ThenShouldPersistBothSymbolsAndRelation()
    {
        // Given
        var callerMethod = new SymbolIndexBuilder()
            .AsMethod("CallerMethod")
            .Build();

        var calleeMethod = new SymbolIndexBuilder()
            .AsMethod("CalleeMethod")
            .Build();

        var methodCall = new MethodCallRelationBuilder()
            .BetweenMethods(callerMethod.Id, calleeMethod.Id)
            .AsDirectCall("test.cs", 25)
            .Build();

        // When
        SUT.SymbolIndexes.AddRange(callerMethod, calleeMethod);
        SUT.MethodCallRelations.Add(methodCall);
        var saveResult = await SUT.SaveChangesAsync();

        // Then
        saveResult.Should().Be(3); // 2 symbols + 1 method call
        
        // Verify the relationship
        using var verifyContext = Db.CreateContext();
        var persistedCall = await verifyContext.MethodCallRelations
            .Include(m => m.CallerSymbol)
            .Include(m => m.CalleeSymbol)
            .SingleAsync(m => m.Id == methodCall.Id);
        
        persistedCall.CallerSymbol.SymbolName.Should().Be("CallerMethod");
        persistedCall.CalleeSymbol.SymbolName.Should().Be("CalleeMethod");
    }

    [Fact]
    public async Task GivenTypeHierarchy_WhenSaveChangesAsync_ThenShouldPersistInheritanceRelationship()
    {
        // Given
        var baseClass = new SymbolIndexBuilder()
            .AsClass("BaseClass")
            .Build();

        var derivedClass = new SymbolIndexBuilder()
            .AsClass("DerivedClass")
            .Build();

        var hierarchy = new TypeHierarchyBuilder()
            .AsDirectInheritance(baseClass.Id, derivedClass.Id)
            .Build();

        // When
        SUT.SymbolIndexes.AddRange(baseClass, derivedClass);
        SUT.TypeHierarchies.Add(hierarchy);
        var saveResult = await SUT.SaveChangesAsync();

        // Then
        saveResult.Should().Be(3); // 2 symbols + 1 hierarchy
        
        // Verify the hierarchy
        using var verifyContext = Db.CreateContext();
        var persistedHierarchy = await verifyContext.TypeHierarchies
            .Include(h => h.BaseSymbol)
            .Include(h => h.DerivedSymbol)
            .SingleAsync(h => h.Id == hierarchy.Id);
        
        persistedHierarchy.BaseSymbol.SymbolName.Should().Be("BaseClass");
        persistedHierarchy.DerivedSymbol.SymbolName.Should().Be("DerivedClass");
    }

    [Fact]
    public async Task GivenComplexSymbolGraph_WhenSaveChangesAsync_ThenShouldPersistAllRelationships()
    {
        // Given - A class with methods that call each other and references
        var testClass = new SymbolIndexBuilder()
            .AsClass("TestClass")
            .Build();

        var method1 = new SymbolIndexBuilder()
            .AsMethod("Method1")
            .Build();

        var method2 = new SymbolIndexBuilder()
            .AsMethod("Method2")
            .Build();

        // Method1 calls Method2
        var methodCall = new MethodCallRelationBuilder()
            .BetweenMethods(method1.Id, method2.Id)
            .AsDirectCall("TestClass.cs", 15)
            .Build();

        // References to the class
        var reference1 = new SymbolReferenceBuilder()
            .ForSymbol(testClass.Id)
            .InFile("usage1.cs")
            .Build();

        var reference2 = new SymbolReferenceBuilder()
            .ForSymbol(testClass.Id)
            .InFile("usage2.cs")
            .Build();

        // When
        SUT.SymbolIndexes.AddRange(testClass, method1, method2);
        SUT.MethodCallRelations.Add(methodCall);
        SUT.SymbolReferences.AddRange(reference1, reference2);
        
        var saveResult = await SUT.SaveChangesAsync();

        // Then
        saveResult.Should().Be(6); // 3 symbols + 1 method call + 2 references
        
        // Verify everything was saved
        using var verifyContext = Db.CreateContext();
        var symbols = await verifyContext.SymbolIndexes.CountAsync();
        var calls = await verifyContext.MethodCallRelations.CountAsync();
        var references = await verifyContext.SymbolReferences.CountAsync();
        
        symbols.Should().Be(3);
        calls.Should().Be(1);
        references.Should().Be(2);
    }
}