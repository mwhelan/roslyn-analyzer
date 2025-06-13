namespace RoslynAnalyzer.SharedKernel;

public interface IDateTimeProvider
{
    DateTime UtcNow { get; }
}
