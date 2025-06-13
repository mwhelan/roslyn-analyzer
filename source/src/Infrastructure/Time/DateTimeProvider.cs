using RoslynAnalyzer.SharedKernel;

namespace RoslynAnalyzer.Infrastructure.Time;

internal sealed class DateTimeProvider : IDateTimeProvider
{
    public DateTime UtcNow => DateTime.UtcNow;
}
