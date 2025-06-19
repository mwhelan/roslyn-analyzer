using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using RoslynAnalyzer.Domain.Model.Symbols;

namespace RoslynAnalyzer.Infrastructure.Database.Configurations.Symbols;

internal sealed class DependencyRelationConfiguration : IEntityTypeConfiguration<DependencyRelation>
{
    public void Configure(EntityTypeBuilder<DependencyRelation> builder)
    {
        builder.HasKey(d => d.Id);

        builder.Property(d => d.DependencyType)
            .HasMaxLength(100)
            .IsRequired();

        // Indexes for performance
        builder.HasIndex(d => d.FromSymbolId);

        builder.HasIndex(d => d.ToSymbolId);

        builder.HasIndex(d => new { d.FromSymbolId, d.ToSymbolId })
            .IsUnique(); // Prevent duplicate relationships

        builder.HasIndex(d => d.DependencyType);

        builder.HasIndex(d => d.UsageCount);

        // Foreign key relationships already configured in SymbolIndexConfiguration
    }
}