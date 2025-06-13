using RoslynAnalyzer.Application.Abstractions.Messaging;

namespace RoslynAnalyzer.Application.Users.Register;

public sealed record RegisterUserCommand(string Email, string FirstName, string LastName, string Password)
    : ICommand<Guid>;
