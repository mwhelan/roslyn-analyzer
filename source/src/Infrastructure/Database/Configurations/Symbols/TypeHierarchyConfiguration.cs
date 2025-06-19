using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using RoslynAnalyzer.Domain.Model.Symbols;

namespace RoslynAnalyzer.Infrastructure.Database.Configurations.Symbols;

internal sealed class TypeHierarchyConfiguration : IEntityTypeConfiguration<TypeHierarchy>
{
    public void Configure(EntityTypeBuilder<TypeHierarchy> builder)
    {
        builder.HasKey(t => t.Id);

        // Indexes for performance
        builder.HasIndex(t => t.BaseSymbolId);

        builder.HasIndex(t => t.DerivedSymbolId);

        builder.HasIndex(t => new { t.BaseSymbolId, t.DerivedSymbolId })
            .IsUnique(); // Prevent duplicate relationships

        builder.HasIndex(t => t.RelationshipKind);

        builder.HasIndex(t => new { t.RelationshipKind, t.IsDirect });

        builder.HasIndex(t => t.Depth);

        // Foreign key relationships already configured in SymbolIndexConfiguration
    }
}