using RoslynAnalyzer.Domain.Model.Symbols;
using TestStack.Dossier;

namespace Tests.Common.RoslynAnalyzer.Builders.Symbols;

public class SymbolReferenceBuilder : TestDataBuilder<SymbolReference, SymbolReferenceBuilder>
{
    public SymbolReferenceBuilder()
    {
        Set(x => x.Id, Guid.NewGuid());
        Set(x => x.SymbolIndexId, Guid.NewGuid());
        Set(x => x.FilePath, "test.cs");
        Set(x => x.Line, 10);
        Set(x => x.Column, 5);
        Set(x => x.UsageKind, ReferenceKind.Read);
        Set(x => x.CodeSnippet, "var result = TestMethod();");
        Set(x => x.ContextJson, "{}");
    }

    // USEFUL methods that set multiple related properties consistently
    public SymbolReferenceBuilder AsMethodCall(Guid symbolId, string fileName, string? codeSnippet = null, int line = 25, int column = 45)
    {
        codeSnippet ??= $"methodCall(); // line {line}";
        return Set(x => x.SymbolIndexId, symbolId)
            .Set(x => x.FilePath, fileName)
            .Set(x => x.Line, line)
            .Set(x => x.Column, column)
            .Set(x => x.UsageKind, ReferenceKind.Call)
            .Set(x => x.CodeSnippet, codeSnippet);
    }

    public SymbolReferenceBuilder AsPropertyRead(string fileName, int line)
    {
        return Set(x => x.FilePath, fileName)
            .Set(x => x.Line, line)
            .Set(x => x.UsageKind, ReferenceKind.Read)
            .Set(x => x.CodeSnippet, $"var value = property; // line {line}");
    }

    public SymbolReferenceBuilder AsPropertyWrite(string fileName, int line)
    {
        return Set(x => x.FilePath, fileName)
            .Set(x => x.Line, line)
            .Set(x => x.UsageKind, ReferenceKind.Write)
            .Set(x => x.CodeSnippet, $"property = value; // line {line}");
    }

    public SymbolReferenceBuilder InFile(string filePath)
    {
        return Set(x => x.FilePath, filePath);
    }

    public SymbolReferenceBuilder ForSymbol(Guid symbolId)
    {
        return Set(x => x.SymbolIndexId, symbolId);
    }
}
