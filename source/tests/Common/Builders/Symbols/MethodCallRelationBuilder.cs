using RoslynAnalyzer.Domain.Model.Symbols;
using TestStack.Dossier;

namespace Tests.Common.RoslynAnalyzer.Builders.Symbols;

public class MethodCallRelationBuilder : TestDataBuilder<MethodCallRelation, MethodCallRelationBuilder>
{
    public MethodCallRelationBuilder()
    {
        Set(x => x.Id, Guid.NewGuid());
        Set(x => x.CallerSymbolId, Guid.NewGuid());
        Set(x => x.CalleeSymbolId, Guid.NewGuid());
        Set(x => x.FilePath, "test.cs");
        Set(x => x.Line, 15);
        Set(x => x.Column, 8);
        Set(x => x.IsDirectCall, true);
        Set(x => x.IsAwaited, (bool?)null);
        Set(x => x.CallType, CallType.Direct);
    }

    // USEFUL methods that set multiple related properties consistently
    public MethodCallRelationBuilder AsDirectCall(string fileName, int line)
    {
        return Set(x => x.FilePath, fileName)
            .Set(x => x.Line, line)
            .Set(x => x.CallType, CallType.Direct)
            .Set(x => x.IsDirectCall, true);
    }

    public MethodCallRelationBuilder AsVirtualCall(string fileName, int line)
    {
        return Set(x => x.FilePath, fileName)
            .Set(x => x.Line, line)
            .Set(x => x.CallType, CallType.Virtual)
            .Set(x => x.IsDirectCall, false);
    }

    public MethodCallRelationBuilder AsInterfaceCall(string fileName, int line)
    {
        return Set(x => x.FilePath, fileName)
            .Set(x => x.Line, line)
            .Set(x => x.CallType, CallType.Interface)
            .Set(x => x.IsDirectCall, false);
    }

    public MethodCallRelationBuilder AsAsyncCall(string fileName, int line, bool isAwaited = true)
    {
        return Set(x => x.FilePath, fileName)
            .Set(x => x.Line, line)
            .Set(x => x.CallType, CallType.Async)
            .Set(x => x.IsAwaited, isAwaited);
    }

    public MethodCallRelationBuilder FromCaller(Guid callerSymbolId)
    {
        return Set(x => x.CallerSymbolId, callerSymbolId);
    }

    public MethodCallRelationBuilder ToCallee(Guid calleeSymbolId)
    {
        return Set(x => x.CalleeSymbolId, calleeSymbolId);
    }

    public MethodCallRelationBuilder BetweenMethods(Guid callerSymbolId, Guid calleeSymbolId)
    {
        return Set(x => x.CallerSymbolId, callerSymbolId)
            .Set(x => x.CalleeSymbolId, calleeSymbolId);
    }
}