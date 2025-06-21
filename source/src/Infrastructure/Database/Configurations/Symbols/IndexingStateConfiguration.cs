using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using RoslynAnalyzer.Domain.Model.Symbols;

namespace RoslynAnalyzer.Infrastructure.Database.Configurations.Symbols;

internal sealed class IndexingStateConfiguration : IEntityTypeConfiguration<IndexingState>
{
    public void Configure(EntityTypeBuilder<IndexingState> builder)
    {
        builder.HasKey(i => i.Id);

        builder.Property(i => i.ProjectId)
            .HasMaxLength(500)
            .IsRequired();

        builder.Property(i => i.SolutionPath)
            .HasMaxLength(1000)
            .IsRequired();

        builder.Property(i => i.ErrorDetails)
            .HasMaxLength(4000);

        // Indexes for performance
        builder.HasIndex(i => i.ProjectId)
            .IsUnique(); // One indexing state per project

        builder.HasIndex(i => i.Status);

        builder.HasIndex(i => i.LastUpdated);
    }
}