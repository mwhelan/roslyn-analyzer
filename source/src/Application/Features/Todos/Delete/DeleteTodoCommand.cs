using RoslynAnalyzer.Application.Abstractions.Messaging;

namespace RoslynAnalyzer.Application.Features.Todos.Delete;

public sealed record DeleteTodoCommand(Guid TodoItemId) : ICommand;
