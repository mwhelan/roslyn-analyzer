using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using RoslynAnalyzer.Domain.Model.Symbols;

namespace RoslynAnalyzer.Infrastructure.Database.Configurations.Symbols;

internal sealed class MethodCallRelationConfiguration : IEntityTypeConfiguration<MethodCallRelation>
{
    public void Configure(EntityTypeBuilder<MethodCallRelation> builder)
    {
        builder.HasKey(m => m.Id);

        builder.Property(m => m.FilePath)
            .HasMaxLength(1000)
            .IsRequired();

        // Indexes for performance
        builder.HasIndex(m => m.CallerSymbolId);

        builder.HasIndex(m => m.CalleeSymbolId);

        builder.HasIndex(m => new { m.CallerSymbolId, m.CalleeSymbolId });

        builder.HasIndex(m => new { m.FilePath, m.Line, m.Column });

        builder.HasIndex(m => m.CallType);

        // Foreign key relationships already configured in SymbolIndexConfiguration
    }
}