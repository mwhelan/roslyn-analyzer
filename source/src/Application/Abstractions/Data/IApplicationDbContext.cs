using Microsoft.EntityFrameworkCore;
using RoslynAnalyzer.Domain.Model.Symbols;
using RoslynAnalyzer.Domain.Model.Todos;
using RoslynAnalyzer.Domain.Model.Users;

namespace RoslynAnalyzer.Application.Abstractions.Data;

public interface IApplicationDbContext
{
    DbSet<User> Users { get; }
    DbSet<TodoItem> TodoItems { get; }
    
    // Roslyn Analysis Domain
    DbSet<SymbolIndex> SymbolIndexes { get; }
    DbSet<SymbolReference> SymbolReferences { get; }
    DbSet<MethodCallRelation> MethodCallRelations { get; }
    DbSet<TypeHierarchy> TypeHierarchies { get; }
    DbSet<DependencyRelation> DependencyRelations { get; }
    DbSet<IndexingState> IndexingStates { get; }

    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
    int SaveChanges();
}
