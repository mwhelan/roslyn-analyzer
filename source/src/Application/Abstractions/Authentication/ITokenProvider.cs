using RoslynAnalyzer.Domain.Model.Users;

namespace RoslynAnalyzer.Application.Abstractions.Authentication;

public interface ITokenProvider
{
    string Create(User user);
}
