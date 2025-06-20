using Microsoft.Extensions.Logging;
using RoslynAnalyzer.Application.Abstractions.Messaging;
using RoslynAnalyzer.Application.Abstractions.Roslyn;
using RoslynAnalyzer.SharedKernel;

namespace RoslynAnalyzer.Application.Symbols.InitializeIndex;

internal sealed class InitializeIndexCommandHandler : ICommandHandler<InitializeIndexCommand, InitializeIndexResponse>
{
    private readonly ISymbolIndexingService _symbolIndexingService;
    private readonly ILogger<InitializeIndexCommandHandler> _logger;

    public InitializeIndexCommandHandler(
        ISymbolIndexingService symbolIndexingService,
        ILogger<InitializeIndexCommandHandler> logger)
    {
        _symbolIndexingService = symbolIndexingService;
        _logger = logger;
    }

    public async Task<Result<InitializeIndexResponse>> Handle(
        InitializeIndexCommand command, 
        CancellationToken cancellationToken)
    {
        // Validate input
        if (string.IsNullOrWhiteSpace(command.SolutionPath))
        {
            return Result.Failure<InitializeIndexResponse>(
                Error.Problem("InitializeIndex.SolutionPathRequired", "Solution path is required"));
        }

        if (!File.Exists(command.SolutionPath))
        {
            return Result.Failure<InitializeIndexResponse>(
                Error.Problem("InitializeIndex.SolutionNotFound", $"Solution file not found: {command.SolutionPath}"));
        }

        try
        {
            _logger.LogInformation("Starting symbol index initialization for {SolutionPath}", command.SolutionPath);

            var result = await _symbolIndexingService.InitializeIndexAsync(command.SolutionPath, cancellationToken);

            var response = new InitializeIndexResponse(
                result.Success,
                result.ErrorMessage,
                result.Duration,
                result.SymbolsIndexed,
                result.ReferencesIndexed,
                result.RelationshipsIndexed);

            if (result.Success)
            {
                _logger.LogInformation("Symbol index initialization completed successfully. Symbols: {Symbols}, Duration: {Duration}ms",
                    result.SymbolsIndexed, result.Duration.TotalMilliseconds);
                
                return Result.Success(response);
            }
            else
            {
                _logger.LogError("Symbol index initialization failed: {ErrorMessage}", result.ErrorMessage);
                
                return Result.Failure<InitializeIndexResponse>(
                    Error.Failure("InitializeIndex.IndexingFailed", result.ErrorMessage ?? "Unknown error occurred"));
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unexpected error during symbol index initialization");
            
            return Result.Failure<InitializeIndexResponse>(
                Error.Failure("InitializeIndex.UnexpectedError", "An unexpected error occurred during indexing"));
        }
    }
}