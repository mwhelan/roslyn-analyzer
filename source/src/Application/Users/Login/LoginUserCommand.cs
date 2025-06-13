using RoslynAnalyzer.Application.Abstractions.Messaging;

namespace RoslynAnalyzer.Application.Users.Login;

public sealed record LoginUserCommand(string Email, string Password) : ICommand<string>;
