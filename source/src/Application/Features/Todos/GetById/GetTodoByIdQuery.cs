using RoslynAnalyzer.Application.Abstractions.Messaging;

namespace RoslynAnalyzer.Application.Features.Todos.GetById;

public sealed record GetTodoByIdQuery(Guid TodoItemId) : IQuery<TodoResponse>;
