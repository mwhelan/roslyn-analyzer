using RoslynAnalyzer.SharedKernel;

namespace RoslynAnalyzer.Domain.Model.Todos;

public sealed record TodoItemDeletedDomainEvent(Guid TodoItemId) : IDomainEvent;
