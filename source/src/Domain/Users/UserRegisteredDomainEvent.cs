using RoslynAnalyzer.SharedKernel;

namespace RoslynAnalyzer.Domain.Users;

public sealed record UserRegisteredDomainEvent(Guid UserId) : IDomainEvent;
