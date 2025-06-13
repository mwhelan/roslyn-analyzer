using RoslynAnalyzer.Application.Abstractions.Messaging;

namespace RoslynAnalyzer.Application.Users.GetById;

public sealed record GetUserByIdQuery(Guid UserId) : IQuery<UserResponse>;
