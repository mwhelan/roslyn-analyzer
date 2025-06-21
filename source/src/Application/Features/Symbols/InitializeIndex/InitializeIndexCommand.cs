using RoslynAnalyzer.Application.Abstractions.Messaging;

namespace RoslynAnalyzer.Application.Features.Symbols.InitializeIndex;

public sealed record InitializeIndexCommand(string SolutionPath) : ICommand<InitializeIndexResponse>;