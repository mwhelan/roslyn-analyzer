using RoslynAnalyzer.SharedKernel;

namespace RoslynAnalyzer.Domain.Todos;

public sealed record TodoItemCreatedDomainEvent(Guid TodoItemId) : IDomainEvent;
