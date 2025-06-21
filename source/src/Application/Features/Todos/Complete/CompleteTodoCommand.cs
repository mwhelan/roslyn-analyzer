using RoslynAnalyzer.Application.Abstractions.Messaging;

namespace RoslynAnalyzer.Application.Features.Todos.Complete;

public sealed record CompleteTodoCommand(Guid TodoItemId) : ICommand;
