using RoslynAnalyzer.Domain.Todos;
using RoslynAnalyzer.Domain.Users;
using Microsoft.EntityFrameworkCore;

namespace RoslynAnalyzer.Application.Abstractions.Data;

public interface IApplicationDbContext
{
    DbSet<User> Users { get; }
    DbSet<TodoItem> TodoItems { get; }

    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
