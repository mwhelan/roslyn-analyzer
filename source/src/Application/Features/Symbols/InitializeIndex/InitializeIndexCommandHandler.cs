using System.Diagnostics;
using Mapster;
using MapsterMapper;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using RoslynAnalyzer.Application.Abstractions.Data;
using RoslynAnalyzer.Application.Abstractions.Messaging;
using RoslynAnalyzer.Application.Abstractions.Roslyn;
using RoslynAnalyzer.Domain.Model.Symbols;
using RoslynAnalyzer.SharedKernel;

namespace RoslynAnalyzer.Application.Features.Symbols.InitializeIndex;

public sealed class InitializeIndexCommandHandler : ICommandHandler<InitializeIndexCommand, InitializeIndexResponse>
{
    private readonly ISolutionLoader _solutionLoader;
    private readonly ISolutionAnalyzer _solutionAnalyzer;
    private readonly ISymbolIndexRepository _symbolIndexRepository;
    private readonly IApplicationDbContext _dbContext;
    private readonly IMapper _mapper;
    private readonly ILogger<InitializeIndexCommandHandler> _logger;

    public InitializeIndexCommandHandler(
        ISolutionLoader solutionLoader,
        ISolutionAnalyzer solutionAnalyzer,
        ISymbolIndexRepository symbolIndexRepository,
        IApplicationDbContext dbContext,
        IMapper mapper,
        ILogger<InitializeIndexCommandHandler> logger)
    {
        _solutionLoader = solutionLoader;
        _solutionAnalyzer = solutionAnalyzer;
        _symbolIndexRepository = symbolIndexRepository;
        _dbContext = dbContext;
        _mapper = mapper;
        _logger = logger;
    }

    public async Task<Result<InitializeIndexResponse>> Handle(
        InitializeIndexCommand command, 
        CancellationToken cancellationToken)
    {
        var stopwatch = Stopwatch.StartNew();
        
        try
        {
            _logger.LogInformation("Starting symbol index initialization for {SolutionPath}", command.SolutionPath);

            // Create initial indexing state
            var indexingState = new IndexingState
            {
                Id = Guid.NewGuid(),
                SolutionPath = command.SolutionPath,
                ProjectId = "solution", // TODO: Make this more specific per project
                Status = IndexingStatus.InProgress,
                LastUpdated = DateTime.UtcNow,
                ProgressPercentage = 0,
                TotalSymbolsIndexed = 0,
                ErrorCount = 0,
                ErrorDetails = string.Empty
            };

            _dbContext.IndexingStates.Add(indexingState);
            await _dbContext.SaveChangesAsync(cancellationToken);

            // Step 1: Load solution using SolutionLoader
            _logger.LogInformation("Loading solution...");
            var solution = await _solutionLoader.LoadSolutionAsync(command.SolutionPath, cancellationToken);

            // Step 2: Analyze solution using SolutionAnalyzer  
            _logger.LogInformation("Analyzing solution with {ProjectCount} projects...", solution.Projects.Count());
            var analysisResult = await _solutionAnalyzer.AnalyzeSolutionAsync(solution, cancellationToken);

            // Step 3: Validate analysis result
            var validation = analysisResult.Validate();
            if (!validation.IsValid)
            {
                var errors = string.Join(", ", validation.Errors);
                _logger.LogError("Analysis result validation failed: {Errors}", errors);
                
                indexingState.Status = IndexingStatus.Failed;
                indexingState.ErrorDetails = $"Validation failed: {errors}";
                await _dbContext.SaveChangesAsync(cancellationToken);
                
                return Result.Failure<InitializeIndexResponse>(
                    SymbolIndexingErrors.IndexingFailedWithMessage($"Analysis validation failed: {errors}"));
            }

            // Step 4: Save to repository using ISymbolIndexRepository
            _logger.LogInformation("Saving analysis result to database...");
            await _symbolIndexRepository.SaveAsync(analysisResult, cancellationToken);

            // Update final indexing state
            indexingState.Status = cancellationToken.IsCancellationRequested ? IndexingStatus.Failed : IndexingStatus.Completed;
            indexingState.LastFullIndex = DateTime.UtcNow;
            indexingState.ProgressPercentage = 100;
            indexingState.TotalSymbolsIndexed = analysisResult.GetTotalSymbolCount();
            await _dbContext.SaveChangesAsync(cancellationToken);

            stopwatch.Stop();

            var indexingResult = IndexingResult.CreateSuccess(
                stopwatch.Elapsed,
                analysisResult.GetTotalSymbolCount(),
                analysisResult.GetTotalReferenceCount(),
                analysisResult.GetTotalRelationshipCount());

            _logger.LogInformation("Symbol index initialization completed successfully. Symbols: {Symbols}, References: {References}, Duration: {Duration}ms",
                indexingResult.SymbolsIndexed, indexingResult.ReferencesIndexed, stopwatch.ElapsedMilliseconds);

            var response = _mapper.Map<InitializeIndexResponse>(indexingResult);
            return Result.Success(response);
        }
        catch (Exception ex)
        {
            stopwatch.Stop();
            _logger.LogError(ex, "Unexpected error during symbol index initialization");

            // Try to update indexing state to failed
            try
            {
                var failedState = await _dbContext.IndexingStates
                    .Where(s => s.SolutionPath == command.SolutionPath)
                    .OrderByDescending(s => s.LastUpdated)
                    .FirstOrDefaultAsync(cancellationToken);
                    
                if (failedState != null)
                {
                    failedState.Status = IndexingStatus.Failed;
                    failedState.ErrorCount++;
                    failedState.ErrorDetails = ex.Message;
                    await _dbContext.SaveChangesAsync(cancellationToken);
                }
            }
            catch
            {
                // Don't let indexing state update failures mask the original error
            }
            
            return Result.Failure<InitializeIndexResponse>(
                SymbolIndexingErrors.IndexingFailedWithMessage(ex.Message));
        }
    }
}