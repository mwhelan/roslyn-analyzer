using RoslynAnalyzer.Domain.Model.Symbols;
using TestStack.Dossier;

namespace Tests.Common.RoslynAnalyzer.Builders.Symbols;

public class TypeHierarchyBuilder : TestDataBuilder<TypeHierarchy, TypeHierarchyBuilder>
{
    public TypeHierarchyBuilder()
    {
        Set(x => x.Id, Guid.NewGuid());
        Set(x => x.BaseSymbolId, Guid.NewGuid());
        Set(x => x.DerivedSymbolId, Guid.NewGuid());
        Set(x => x.RelationshipKind, TypeRelationshipKind.BaseClass);
        Set(x => x.IsDirect, true);
        Set(x => x.Depth, 0);
    }

    // USEFUL methods that set multiple related properties consistently
    public TypeHierarchyBuilder AsDirectInheritance(Guid baseSymbolId, Guid derivedSymbolId)
    {
        return Set(x => x.BaseSymbolId, baseSymbolId)
            .Set(x => x.DerivedSymbolId, derivedSymbolId)
            .Set(x => x.RelationshipKind, TypeRelationshipKind.BaseClass)
            .Set(x => x.IsDirect, true)
            .Set(x => x.Depth, 0);
    }

    public TypeHierarchyBuilder AsInterfaceImplementation(Guid interfaceSymbolId, Guid implementingSymbolId)
    {
        return Set(x => x.BaseSymbolId, interfaceSymbolId)
            .Set(x => x.DerivedSymbolId, implementingSymbolId)
            .Set(x => x.RelationshipKind, TypeRelationshipKind.Implementation)
            .Set(x => x.IsDirect, true)
            .Set(x => x.Depth, 0);
    }

    public TypeHierarchyBuilder AsIndirectInheritance(Guid baseSymbolId, Guid derivedSymbolId, int depth)
    {
        return Set(x => x.BaseSymbolId, baseSymbolId)
            .Set(x => x.DerivedSymbolId, derivedSymbolId)
            .Set(x => x.RelationshipKind, TypeRelationshipKind.BaseClass)
            .Set(x => x.IsDirect, false)
            .Set(x => x.Depth, depth);
    }

    public TypeHierarchyBuilder FromBase(Guid baseSymbolId)
    {
        return Set(x => x.BaseSymbolId, baseSymbolId);
    }

    public TypeHierarchyBuilder ToDerived(Guid derivedSymbolId)
    {
        return Set(x => x.DerivedSymbolId, derivedSymbolId);
    }

    public TypeHierarchyBuilder BetweenTypes(Guid baseSymbolId, Guid derivedSymbolId)
    {
        return Set(x => x.BaseSymbolId, baseSymbolId)
            .Set(x => x.DerivedSymbolId, derivedSymbolId);
    }
}