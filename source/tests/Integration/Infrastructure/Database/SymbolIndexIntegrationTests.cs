using RoslynAnalyzer.Application.Abstractions.Data;
using RoslynAnalyzer.Domain.Model.Symbols;
using Tests.Common.RoslynAnalyzer.Builders.Symbols;
using Tests.Common.RoslynAnalyzer.Database;
using Tests.Integration.RoslynAnalyzer.TestFramework;

namespace Tests.Integration.RoslynAnalyzer.Infrastructure.Database;

public class SymbolIndexIntegrationTests : IntegrationTestsFor<IApplicationDbContext>
{
    public SymbolIndexIntegrationTests(AssemblyFixture assemblyFixture) : base(assemblyFixture) { }

    [Fact]
    public void GivenValidSymbolIndex_WhenAdd_ThenShouldPersistToDatabase()
    {
        // Given (Arrange)
        var expected = new SymbolIndexBuilder().AsClass("TestClass").Build();

        // When (Act) - use SUT for operation being tested
        SUT.SymbolIndexes.Add(expected);
        SUT.SaveChanges();

        // Then (Assert) - verify result using Db
        var actual = Db.Find<SymbolIndex>(expected.Id);
        actual.Should().BeEquivalentTo(expected, options => options
            .Excluding(x => x.DomainEvents));
    }

    [Fact]
    public void GivenExistingSymbolIndex_WhenFind_ThenShouldReturnCorrectEntity()
    {
        // Given (Arrange) - use Db for setup
        var expected = new SymbolIndexBuilder().AsClass("FindTestClass").Persist();

        // When (Act) - use SUT for operation being tested
        var actual = SUT.SymbolIndexes.Find(expected.Id);

        // Then (Assert) - verify result
        actual.Should().BeEquivalentTo(expected, options => options
            .Excluding(x => x.DomainEvents));
    }

    [Fact]
    public void GivenExistingSymbolIndex_WhenUpdate_ThenShouldModifyEntity()
    {
        // Given (Arrange) - use Db for setup
        var original = new SymbolIndexBuilder().AsClass("OriginalName").Persist();

        // When (Act) - use SUT for operation being tested
        original.SymbolName = "UpdatedName";
        original.FileContentHash = "newHash123";
        SUT.SymbolIndexes.Update(original);
        SUT.SaveChanges();

        // Then (Assert) - verify result using Db
        var actual = Db.Find<SymbolIndex>(original.Id);
        actual.Should().NotBeNull();
        actual!.SymbolName.Should().Be("UpdatedName");
        actual.FileContentHash.Should().Be("newHash123");
        actual.Id.Should().Be(original.Id);
    }

    [Fact]
    public void GivenExistingSymbolIndex_WhenRemove_ThenShouldDeleteFromDatabase()
    {
        // Given (Arrange) - use Db for setup
        var symbolIndex = new SymbolIndexBuilder().AsClass("ToBeDeleted").Persist();

        // When (Act) - use SUT for operation being tested
        SUT.SymbolIndexes.Remove(symbolIndex);
        SUT.SaveChanges();

        // Then (Assert) - verify result using Db
        var deleted = Db.Find<SymbolIndex>(symbolIndex.Id);
        deleted.Should().BeNull();
    }

    [Fact]
    public void GivenMultipleSymbolIndexes_WhenAddRange_ThenShouldPersistAll()
    {
        // Given (Arrange)
        var expected = new[]
        {
            new SymbolIndexBuilder().AsClass("Class1").Build(),
            new SymbolIndexBuilder().AsClass("Class2").Build(),
            new SymbolIndexBuilder().AsClass("Class3").Build()
        };

        // When (Act) - use SUT for operation being tested
        SUT.SymbolIndexes.AddRange(expected);
        SUT.SaveChanges();

        // Then (Assert) - verify result using Db
        var actual = Db.ExecuteDbContext(db => db.SymbolIndexes
            .Where(s => expected.Select(e => e.Id).Contains(s.Id))
            .ToList());

        actual.Should().BeEquivalentTo(expected, options => options
            .Excluding(x => x.DomainEvents));
    }

    [Fact]
    public void GivenSymbolIndexWithSpecificKind_WhenQueryByKind_ThenShouldFilterCorrectly()
    {
        // Given (Arrange) - use Db for setup
        var expectedClass = new SymbolIndexBuilder().AsClass("TestClass").Persist();
        new SymbolIndexBuilder().AsMethod("TestMethod").Persist();

        // When (Act) - use SUT for operation being tested
        var actualClasses = SUT.SymbolIndexes.Where(s => s.Kind == SymbolKind.Class).ToList();

        // Then (Assert) - verify result
        actualClasses.Should().ContainSingle()
            .Which.Should().BeEquivalentTo(expectedClass, options => options
                .Excluding(x => x.DomainEvents));
    }

    [Fact]
    public void GivenSymbolIndexWithComplexData_WhenAdd_ThenShouldHandleComplexData()
    {
        // Given (Arrange)
        var expected = new SymbolIndexBuilder()
            .AsClass("ComplexSymbol")
            .Set(x => x.FullyQualifiedName, "Very.Long.Namespace.Path.ComplexSymbol")
            .Set(x => x.DeclarationLine, 100)
            .Set(x => x.DeclarationColumn, 25)
            .Build();

        // When (Act) - use SUT for operation being tested
        SUT.SymbolIndexes.Add(expected);
        SUT.SaveChanges();

        // Then (Assert) - verify result using Db
        var actual = Db.Find<SymbolIndex>(expected.Id);
        actual.Should().BeEquivalentTo(expected, options => options
            .Excluding(x => x.DomainEvents));
    }
}