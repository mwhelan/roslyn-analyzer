using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using RoslynAnalyzer.Domain.Model.Symbols;

namespace RoslynAnalyzer.Infrastructure.Database.Configurations.Symbols;

internal sealed class SymbolIndexConfiguration : IEntityTypeConfiguration<SymbolIndex>
{
    public void Configure(EntityTypeBuilder<SymbolIndex> builder)
    {
        builder.HasKey(s => s.Id);

        builder.Property(s => s.SymbolName)
            .HasMaxLength(500)
            .IsRequired();

        builder.Property(s => s.FullyQualifiedName)
            .HasMaxLength(2000)
            .IsRequired();

        builder.Property(s => s.ProjectId)
            .HasMaxLength(100)
            .IsRequired();

        builder.Property(s => s.DeclarationFile)
            .HasMaxLength(1000)
            .IsRequired();

        builder.Property(s => s.FileContentHash)
            .HasMaxLength(64)
            .IsRequired();

        // Indexes for performance as defined in technical spec
        builder.HasIndex(s => s.FullyQualifiedName)
            .IsUnique();

        builder.HasIndex(s => s.SymbolName);

        builder.HasIndex(s => new { s.ProjectId, s.Kind });

        builder.HasIndex(s => s.DeclarationFile);

        builder.HasIndex(s => s.FileContentHash);

        // Configure relationships
        builder.HasMany(s => s.References)
            .WithOne(r => r.Symbol)
            .HasForeignKey(r => r.SymbolIndexId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasMany(s => s.CalledByMethods)
            .WithOne(c => c.CalleeSymbol)
            .HasForeignKey(c => c.CalleeSymbolId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasMany(s => s.CallsToMethods)
            .WithOne(c => c.CallerSymbol)
            .HasForeignKey(c => c.CallerSymbolId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasMany(s => s.BaseTypes)
            .WithOne(t => t.DerivedSymbol)
            .HasForeignKey(t => t.DerivedSymbolId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasMany(s => s.DerivedTypes)
            .WithOne(t => t.BaseSymbol)
            .HasForeignKey(t => t.BaseSymbolId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasMany(s => s.DependsOn)
            .WithOne(d => d.FromSymbol)
            .HasForeignKey(d => d.FromSymbolId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasMany(s => s.DependedOnBy)
            .WithOne(d => d.ToSymbol)
            .HasForeignKey(d => d.ToSymbolId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}