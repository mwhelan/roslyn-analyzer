using RoslynAnalyzer.Domain.Model.Symbols;
using TestStack.Dossier;

namespace Tests.Common.RoslynAnalyzer.Builders.Symbols;

public class SymbolIndexBuilder : TestDataBuilder<SymbolIndex, SymbolIndexBuilder>
{
    private static readonly DateTime FixedTimestamp = new DateTime(2025, 6, 20, 18, 0, 0, DateTimeKind.Utc);

    public SymbolIndexBuilder()
    {
        Set(x => x.Id, Guid.NewGuid());
        Set(x => x.SymbolName, "TestSymbol");
        Set(x => x.FullyQualifiedName, "Test.Namespace.TestSymbol");
        Set(x => x.Kind, SymbolKind.Class);
        Set(x => x.ProjectId, "TestProject");
        Set(x => x.DeclarationFile, "TestFile.cs");
        Set(x => x.DeclarationLine, 10);
        Set(x => x.DeclarationColumn, 5);
        Set(x => x.LastIndexed, FixedTimestamp);
        Set(x => x.FileContentHash, "abc123hash");

        // Set navigation properties to empty collections to match actual entity behavior
        Set(x => x.References, new List<SymbolReference>());
        Set(x => x.CalledByMethods, new List<MethodCallRelation>());
        Set(x => x.CallsToMethods, new List<MethodCallRelation>());
        Set(x => x.BaseTypes, new List<TypeHierarchy>());
        Set(x => x.DerivedTypes, new List<TypeHierarchy>());
        Set(x => x.DependsOn, new List<DependencyRelation>());
        Set(x => x.DependedOnBy, new List<DependencyRelation>());
    }

    // USEFUL methods that set multiple related properties consistently
    public SymbolIndexBuilder AsClass(string className)
    {
        return Set(x => x.SymbolName, className)
            .Set(x => x.Kind, SymbolKind.Class)
            .Set(x => x.FullyQualifiedName, $"Test.Namespace.{className}")
            .Set(x => x.DeclarationFile, $"{className}.cs");
    }

    public SymbolIndexBuilder AsMethod(string methodName)
    {
        return Set(x => x.SymbolName, methodName)
            .Set(x => x.Kind, SymbolKind.Method)
            .Set(x => x.FullyQualifiedName, $"Test.Namespace.TestClass.{methodName}")
            .Set(x => x.DeclarationFile, "TestClass.cs");
    }

    public SymbolIndexBuilder AsProperty(string propertyName)
    {
        return Set(x => x.SymbolName, propertyName)
            .Set(x => x.Kind, SymbolKind.Property)
            .Set(x => x.FullyQualifiedName, $"Test.Namespace.TestClass.{propertyName}")
            .Set(x => x.DeclarationFile, "TestClass.cs");
    }

    public SymbolIndexBuilder InProject(string projectId)
    {
        return Set(x => x.ProjectId, projectId)
            .Set(x => x.DeclarationFile, $"{projectId}/TestFile.cs");
    }
}