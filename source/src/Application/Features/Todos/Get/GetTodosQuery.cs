using RoslynAnalyzer.Application.Abstractions.Messaging;

namespace RoslynAnalyzer.Application.Features.Todos.Get;

public sealed record GetTodosQuery(Guid UserId) : IQuery<List<TodoResponse>>;
