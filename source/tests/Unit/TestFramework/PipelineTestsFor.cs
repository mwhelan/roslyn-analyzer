using Microsoft.Extensions.Logging;
using Tests.Common.RoslynAnalyzer.Assertions;

namespace Tests.Unit.RoslynAnalyzer.TestFramework;

/// <summary>
/// Base class for testing command/query handlers with the full pipeline including validation and logging.
/// Inherits from UnitTestsFor to get automocking container magic.
/// </summary>
public abstract class PipelineTestsFor<TSubject> : UnitTestsFor<TSubject>
    where TSubject : class
{
    /// <summary>
    /// Gets the logger mock to verify logging behavior
    /// </summary>
    protected ILogger<TSubject> LoggerMock => GetMock<ILogger<TSubject>>();
}