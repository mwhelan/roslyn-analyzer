using RoslynAnalyzer.Domain.Model.Symbols;
using TestStack.Dossier;

namespace Tests.Common.RoslynAnalyzer.Builders.Symbols;

public class DependencyRelationBuilder : TestDataBuilder<DependencyRelation, DependencyRelationBuilder>
{
    public DependencyRelationBuilder()
    {
        Set(x => x.Id, Guid.NewGuid());
        Set(x => x.FromSymbolId, Guid.NewGuid());
        Set(x => x.ToSymbolId, Guid.NewGuid());
        Set(x => x.UsageCount, 1);
        Set(x => x.DependencyType, "Uses");
        Set(x => x.FirstSeenAt, DateTime.UtcNow);
        Set(x => x.LastSeenAt, DateTime.UtcNow);
    }

    public DependencyRelationBuilder WithFromSymbol(Guid fromSymbolId)
    {
        return Set(x => x.FromSymbolId, fromSymbolId);
    }

    public DependencyRelationBuilder WithToSymbol(Guid toSymbolId)
    {
        return Set(x => x.ToSymbolId, toSymbolId);
    }

    public DependencyRelationBuilder WithUsageCount(int count)
    {
        return Set(x => x.UsageCount, count);
    }

    public DependencyRelationBuilder AsUsage()
    {
        return Set(x => x.DependencyType, "Uses");
    }

    public DependencyRelationBuilder AsInheritance()
    {
        return Set(x => x.DependencyType, "Inherits");
    }

    public DependencyRelationBuilder AsImplementation()
    {
        return Set(x => x.DependencyType, "Implements");
    }
}