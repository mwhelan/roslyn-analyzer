using RoslynAnalyzer.SharedKernel;

namespace RoslynAnalyzer.Domain.Model.Todos;

public sealed record TodoItemCreatedDomainEvent(Guid TodoItemId) : IDomainEvent;
