using RoslynAnalyzer.Application.Features.Symbols.AnalyzeDependencies;
using RoslynAnalyzer.Application.Features.Symbols.FindImplementations;
using RoslynAnalyzer.Application.Features.Symbols.FindReferences;
using RoslynAnalyzer.Application.Features.Symbols.GetCallGraph;
using RoslynAnalyzer.Application.Features.Symbols.GetTypeHierarchy;

namespace Tests.Component.RoslynAnalyzer.Accuracy;

/// <summary>
/// Represents expected results for MCP endpoint accuracy testing
/// </summary>
public sealed record AccuracyTestScenario(
    string SymbolName,
    string TestDescription,
    ExpectedMcpResults ExpectedResults
);

/// <summary>
/// Expected results for all MCP tools for a given symbol
/// </summary>
public sealed record ExpectedMcpResults(
    ExpectedFindReferencesResult? FindReferences = null,
    ExpectedGetCallGraphResult? GetCallGraph = null,
    ExpectedGetTypeHierarchyResult? GetTypeHierarchy = null,
    ExpectedAnalyzeDependenciesResult? AnalyzeDependencies = null,
    ExpectedFindImplementationsResult? FindImplementations = null
);

/// <summary>
/// Expected FindReferences results
/// </summary>
public sealed record ExpectedFindReferencesResult(
    int TotalCount,
    ExpectedReference[] References
);

public sealed record ExpectedReference(
    string FilePath,
    int Line,
    int Column,
    string CodeSnippet,
    string UsageKind
);

/// <summary>
/// Expected GetCallGraph results
/// </summary>
public sealed record ExpectedGetCallGraphResult(
    ExpectedMethodInfo Method,
    ExpectedMethodInfo[] Callers,
    ExpectedMethodInfo[] Callees
);

public sealed record ExpectedMethodInfo(
    string Name,
    string ClassName,
    string FilePath,
    int Line,
    string FullyQualifiedName,
    ExpectedCallSiteInfo[]? CallSites = null
);

public sealed record ExpectedCallSiteInfo(
    string FilePath,
    int Line,
    int Column
);

/// <summary>
/// Expected GetTypeHierarchy results
/// </summary>
public sealed record ExpectedGetTypeHierarchyResult(
    ExpectedTypeInfo Type,
    ExpectedTypeInfo[] BaseTypes,
    ExpectedTypeInfo[] DerivedTypes,
    ExpectedTypeInfo[] Interfaces
);

public sealed record ExpectedTypeInfo(
    string Name,
    string Kind,
    string FilePath,
    int Line,
    string FullyQualifiedName
);

/// <summary>
/// Expected AnalyzeDependencies results
/// </summary>
public sealed record ExpectedAnalyzeDependenciesResult(
    string Target,
    string TargetType,
    ExpectedDependencyInfo[] Dependencies,
    ExpectedDependencyInfo[] Dependents
);

public sealed record ExpectedDependencyInfo(
    string Name,
    string Kind,
    string FilePath,
    int UsageCount,
    string FullyQualifiedName
);

/// <summary>
/// Expected FindImplementations results
/// </summary>
public sealed record ExpectedFindImplementationsResult(
    ExpectedInterfaceInfo Interface,
    ExpectedImplementationInfo[] Implementations,
    int TotalCount
);

public sealed record ExpectedInterfaceInfo(
    string Name,
    string Kind,
    string FilePath,
    int Line,
    string FullyQualifiedName
);

public sealed record ExpectedImplementationInfo(
    string Name,
    string Kind,
    string FilePath,
    int Line,
    string FullyQualifiedName
);

/// <summary>
/// Accuracy test report
/// </summary>
public sealed record AccuracyTestReport(
    string TestSuiteName,
    DateTime ExecutedAt,
    int TotalTests,
    int PassedTests,
    int FailedTests,
    AccuracyTestResult[] Results
)
{
    public double SuccessRate => TotalTests > 0 ? (double)PassedTests / TotalTests * 100 : 0;
    
    public string GetSummary() => 
        $"Accuracy Test Report: {PassedTests}/{TotalTests} passed ({SuccessRate:F1}%)";
        
    public string GetDetailedReport()
    {
        var report = new System.Text.StringBuilder();
        report.AppendLine($"=== {TestSuiteName} Accuracy Report ===");
        report.AppendLine($"Executed: {ExecutedAt:yyyy-MM-dd HH:mm:ss}");
        report.AppendLine($"Success Rate: {SuccessRate:F1}% ({PassedTests}/{TotalTests})");
        report.AppendLine();
        
        // Group results by MCP tool for better analysis
        var toolGroups = Results.GroupBy(r => r.McpTool).OrderBy(g => g.Key);
        report.AppendLine("RESULTS BY TOOL:");
        foreach (var toolGroup in toolGroups)
        {
            var toolPassed = toolGroup.Count(r => r.Passed);
            var toolTotal = toolGroup.Count();
            var toolRate = toolTotal > 0 ? (double)toolPassed / toolTotal * 100 : 0;
            report.AppendLine($"  {toolGroup.Key}: {toolPassed}/{toolTotal} ({toolRate:F1}%)");
        }
        report.AppendLine();
        
        var failedResults = Results.Where(r => !r.Passed).ToArray();
        if (failedResults.Any())
        {
            report.AppendLine("FAILED TESTS:");
            foreach (var failure in failedResults)
            {
                report.AppendLine($"  ❌ {failure.TestName}");
                report.AppendLine($"     Symbol: {failure.SymbolName}");
                report.AppendLine($"     Tool: {failure.McpTool}");
                report.AppendLine($"     Error: {failure.ErrorMessage}");
                
                // Add expected vs actual details if available
                if (failure.ExpectedResult != null && failure.ActualResult != null)
                {
                    report.AppendLine($"     Expected: {System.Text.Json.JsonSerializer.Serialize(failure.ExpectedResult)}");
                    report.AppendLine($"     Actual: {System.Text.Json.JsonSerializer.Serialize(failure.ActualResult)}");
                }
                report.AppendLine();
            }
        }
        
        var passedResults = Results.Where(r => r.Passed).ToArray();
        if (passedResults.Any())
        {
            report.AppendLine("PASSED TESTS:");
            foreach (var passed in passedResults)
            {
                report.AppendLine($"  ✅ {passed.TestName}");
            }
        }
        
        return report.ToString();
    }
}

public sealed record AccuracyTestResult(
    string TestName,
    string SymbolName,
    string McpTool,
    bool Passed,
    string? ErrorMessage = null,
    object? ExpectedResult = null,
    object? ActualResult = null
);