using System.Reflection;
using RoslynAnalyzer.Application.Abstractions.Messaging;
using RoslynAnalyzer.Domain.Model.Users;
using RoslynAnalyzer.Infrastructure.Database;
using RoslynAnalyzer.McpServer;

namespace Tests.Architecture.RoslynAnalyzer;

public abstract class BaseTest
{
    protected static readonly Assembly DomainAssembly = typeof(User).Assembly;
    protected static readonly Assembly ApplicationAssembly = typeof(ICommand).Assembly;
    protected static readonly Assembly InfrastructureAssembly = typeof(AppDbContext).Assembly;
    protected static readonly Assembly PresentationAssembly = typeof(Program).Assembly;
}
