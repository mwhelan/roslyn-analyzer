using Microsoft.EntityFrameworkCore;
using RoslynAnalyzer.Domain.Model.Todos;
using RoslynAnalyzer.Domain.Model.Users;

namespace RoslynAnalyzer.Application.Abstractions.Data;

public interface IApplicationDbContext
{
    DbSet<User> Users { get; }
    DbSet<TodoItem> TodoItems { get; }

    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
