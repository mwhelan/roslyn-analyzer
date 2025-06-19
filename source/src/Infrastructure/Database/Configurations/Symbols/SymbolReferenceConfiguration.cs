using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using RoslynAnalyzer.Domain.Model.Symbols;

namespace RoslynAnalyzer.Infrastructure.Database.Configurations.Symbols;

internal sealed class SymbolReferenceConfiguration : IEntityTypeConfiguration<SymbolReference>
{
    public void Configure(EntityTypeBuilder<SymbolReference> builder)
    {
        builder.HasKey(r => r.Id);

        builder.Property(r => r.FilePath)
            .HasMaxLength(1000)
            .IsRequired();

        builder.Property(r => r.CodeSnippet)
            .HasMaxLength(2000);

        builder.Property(r => r.ContextJson)
            .HasColumnType("jsonb"); // PostgreSQL JSONB for efficient JSON queries

        // Indexes for performance
        builder.HasIndex(r => r.SymbolIndexId);

        builder.HasIndex(r => new { r.FilePath, r.Line, r.Column });

        builder.HasIndex(r => r.UsageKind);

        // Foreign key relationship already configured in SymbolIndexConfiguration
    }
}