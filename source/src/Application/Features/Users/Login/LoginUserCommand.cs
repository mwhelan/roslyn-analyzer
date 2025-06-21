using RoslynAnalyzer.Application.Abstractions.Messaging;

namespace RoslynAnalyzer.Application.Features.Users.Login;

public sealed record LoginUserCommand(string Email, string Password) : ICommand<string>;
