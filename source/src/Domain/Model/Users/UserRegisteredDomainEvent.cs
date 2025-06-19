using RoslynAnalyzer.SharedKernel;

namespace RoslynAnalyzer.Domain.Model.Users;

public sealed record UserRegisteredDomainEvent(Guid UserId) : IDomainEvent;
