using RoslynAnalyzer.SharedKernel;

namespace RoslynAnalyzer.Domain.Model.Symbols;

public static class SymbolIndexingErrors
{
    public static readonly Error SolutionPathRequired = Error.Problem(
        "SymbolIndexing.SolutionPathRequired",
        "Solution path is required");

    public static Error SolutionNotFound(string solutionPath) => Error.Problem(
        "SymbolIndexing.SolutionNotFound",
        $"Solution file not found: {solutionPath}");

    public static readonly Error IndexingFailed = Error.Failure(
        "SymbolIndexing.IndexingFailed",
        "An error occurred during symbol indexing");

    public static Error IndexingFailedWithMessage(string message) => Error.Failure(
        "SymbolIndexing.IndexingFailed",
        $"Symbol indexing failed: {message}");

    public static readonly Error UnexpectedError = Error.Failure(
        "SymbolIndexing.UnexpectedError",
        "An unexpected error occurred during symbol indexing");
}