using Microsoft.EntityFrameworkCore;
using RoslynAnalyzer.Application.Abstractions.Data;
using RoslynAnalyzer.Domain.Model.Symbols;
using RoslynAnalyzer.Domain.Model.Todos;
using RoslynAnalyzer.Domain.Model.Users;
using RoslynAnalyzer.Infrastructure.DomainEvents;
using RoslynAnalyzer.SharedKernel;

namespace RoslynAnalyzer.Infrastructure.Database;

public sealed class AppDbContext(
    DbContextOptions<AppDbContext> options,
    IDomainEventsDispatcher domainEventsDispatcher)
    : DbContext(options), IApplicationDbContext
{
    public DbSet<User> Users { get; set; }

    public DbSet<TodoItem> TodoItems { get; set; }

    // Roslyn Analysis Domain
    public DbSet<SymbolIndex> SymbolIndexes { get; set; }
    public DbSet<SymbolReference> SymbolReferences { get; set; }
    public DbSet<MethodCallRelation> MethodCallRelations { get; set; }
    public DbSet<TypeHierarchy> TypeHierarchies { get; set; }
    public DbSet<DependencyRelation> DependencyRelations { get; set; }
    public DbSet<IndexingState> IndexingStates { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);

        modelBuilder.HasDefaultSchema(Schemas.Default);
    }

    public override async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        // When should you publish domain events?
        //
        // 1. BEFORE calling SaveChangesAsync
        //     - domain events are part of the same transaction
        //     - immediate consistency
        // 2. AFTER calling SaveChangesAsync
        //     - domain events are a separate transaction
        //     - eventual consistency
        //     - handlers can fail

        int result = await base.SaveChangesAsync(cancellationToken);

        await PublishDomainEventsAsync();

        return result;
    }

    private async Task PublishDomainEventsAsync()
    {
        var domainEvents = ChangeTracker
            .Entries<Entity>()
            .Select(entry => entry.Entity)
            .SelectMany(entity =>
            {
                List<IDomainEvent> domainEvents = entity.DomainEvents;

                entity.ClearDomainEvents();

                return domainEvents;
            })
            .ToList();

        await domainEventsDispatcher.DispatchAsync(domainEvents);
    }
}
