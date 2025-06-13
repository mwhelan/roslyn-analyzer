using RoslynAnalyzer.SharedKernel;

namespace RoslynAnalyzer.Domain.Todos;

public sealed record TodoItemCompletedDomainEvent(Guid TodoItemId) : IDomainEvent;
