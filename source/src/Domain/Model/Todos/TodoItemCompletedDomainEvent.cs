using RoslynAnalyzer.SharedKernel;

namespace RoslynAnalyzer.Domain.Model.Todos;

public sealed record TodoItemCompletedDomainEvent(Guid TodoItemId) : IDomainEvent;
