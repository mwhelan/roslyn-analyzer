using RoslynAnalyzer.SharedKernel;

namespace RoslynAnalyzer.Domain.Todos;

public sealed record TodoItemDeletedDomainEvent(Guid TodoItemId) : IDomainEvent;
