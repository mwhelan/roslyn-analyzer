using RoslynAnalyzer.Application.Abstractions.Messaging;

namespace RoslynAnalyzer.Application.Symbols.InitializeIndex;

public sealed record InitializeIndexCommand(string SolutionPath) : ICommand<InitializeIndexResponse>;