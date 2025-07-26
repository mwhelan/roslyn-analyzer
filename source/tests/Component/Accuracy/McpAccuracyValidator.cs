using ModelContextProtocol.Client;
using RoslynAnalyzer.Application.Features.Symbols.AnalyzeDependencies;
using RoslynAnalyzer.Application.Features.Symbols.FindImplementations;
using RoslynAnalyzer.Application.Features.Symbols.FindReferences;
using RoslynAnalyzer.Application.Features.Symbols.GetCallGraph;
using RoslynAnalyzer.Application.Features.Symbols.GetTypeHierarchy;
using Tests.Component.RoslynAnalyzer.TestFramework.Mcp;

namespace Tests.Component.RoslynAnalyzer.Accuracy;

/// <summary>
/// Validates MCP endpoint accuracy by comparing actual results against expected results
/// </summary>
public sealed class McpAccuracyValidator
{
    private readonly IMcpClient _mcpClient;
    private readonly CustomersApiStaticAnalyzer _staticAnalyzer;
    
    public McpAccuracyValidator(IMcpClient mcpClient)
    {
        _mcpClient = mcpClient;
        _staticAnalyzer = new CustomersApiStaticAnalyzer();
    }
    
    /// <summary>
    /// Run comprehensive accuracy validation for all MCP tools
    /// </summary>
    public async Task<AccuracyTestReport> ValidateAllMcpToolsAsync()
    {
        var scenarios = _staticAnalyzer.GenerateAllTestScenarios();
        var results = new List<AccuracyTestResult>();
        
        foreach (var scenario in scenarios)
        {
            var scenarioResults = await ValidateScenarioAsync(scenario);
            results.AddRange(scenarioResults);
        }
        
        var passedCount = results.Count(r => r.Passed);
        var failedCount = results.Count(r => !r.Passed);
        
        return new AccuracyTestReport(
            TestSuiteName: "CustomersApi MCP Accuracy Tests",
            ExecutedAt: DateTime.UtcNow,
            TotalTests: results.Count,
            PassedTests: passedCount,
            FailedTests: failedCount,
            Results: results.ToArray()
        );
    }
    
    internal async Task<AccuracyTestResult[]> ValidateScenarioAsync(AccuracyTestScenario scenario)
    {
        var results = new List<AccuracyTestResult>();
        
        // Test FindReferences if expected result is provided
        if (scenario.ExpectedResults.FindReferences != null)
        {
            var result = await ValidateFindReferencesAsync(scenario.SymbolName, scenario.ExpectedResults.FindReferences);
            results.Add(result);
        }
        
        // Test GetCallGraph if expected result is provided
        if (scenario.ExpectedResults.GetCallGraph != null)
        {
            var result = await ValidateGetCallGraphAsync(scenario.SymbolName, scenario.ExpectedResults.GetCallGraph);
            results.Add(result);
        }
        
        // Test GetTypeHierarchy if expected result is provided
        if (scenario.ExpectedResults.GetTypeHierarchy != null)
        {
            var result = await ValidateGetTypeHierarchyAsync(scenario.SymbolName, scenario.ExpectedResults.GetTypeHierarchy);
            results.Add(result);
        }
        
        // Test AnalyzeDependencies if expected result is provided
        if (scenario.ExpectedResults.AnalyzeDependencies != null)
        {
            var result = await ValidateAnalyzeDependenciesAsync(scenario.SymbolName, scenario.ExpectedResults.AnalyzeDependencies);
            results.Add(result);
        }
        
        // Test FindImplementations if expected result is provided
        if (scenario.ExpectedResults.FindImplementations != null)
        {
            var result = await ValidateFindImplementationsAsync(scenario.SymbolName, scenario.ExpectedResults.FindImplementations);
            results.Add(result);
        }
        
        return results.ToArray();
    }
    
    private async Task<AccuracyTestResult> ValidateFindReferencesAsync(string symbolName, ExpectedFindReferencesResult expected)
    {
        try
        {
            var response = await _mcpClient.CallTool<FindReferencesResponseDto>(
                McpTools.FindReferences, nameof(symbolName), symbolName);
            
            if (!response.Success)
            {
                return new AccuracyTestResult(
                    TestName: $"FindReferences - {symbolName}",
                    SymbolName: symbolName,
                    McpTool: "FindReferences",
                    Passed: false,
                    ErrorMessage: "MCP call failed"
                );
            }
            
            var actual = response.Data;
            
            // Validate total count
            if (actual.totalCount != expected.TotalCount)
            {
                return new AccuracyTestResult(
                    TestName: $"FindReferences - {symbolName}",
                    SymbolName: symbolName,
                    McpTool: "FindReferences", 
                    Passed: false,
                    ErrorMessage: $"Total count mismatch. Expected: {expected.TotalCount}, Actual: {actual.totalCount}",
                    ExpectedResult: expected,
                    ActualResult: actual
                );
            }
            
            // Validate reference count matches
            if (actual.references.Length != expected.References.Length)
            {
                return new AccuracyTestResult(
                    TestName: $"FindReferences - {symbolName}",
                    SymbolName: symbolName,
                    McpTool: "FindReferences",
                    Passed: false,
                    ErrorMessage: $"Reference array length mismatch. Expected: {expected.References.Length}, Actual: {actual.references.Length}",
                    ExpectedResult: expected,
                    ActualResult: actual
                );
            }
            
            // For now, just validate counts. Full reference validation could be added later
            return new AccuracyTestResult(
                TestName: $"FindReferences - {symbolName}",
                SymbolName: symbolName,
                McpTool: "FindReferences",
                Passed: true
            );
        }
        catch (Exception ex)
        {
            return new AccuracyTestResult(
                TestName: $"FindReferences - {symbolName}",
                SymbolName: symbolName,
                McpTool: "FindReferences",
                Passed: false,
                ErrorMessage: $"Exception: {ex.Message}"
            );
        }
    }
    
    private async Task<AccuracyTestResult> ValidateGetCallGraphAsync(string symbolName, ExpectedGetCallGraphResult expected)
    {
        try
        {
            var response = await _mcpClient.CallTool<GetCallGraphResponse>(
                McpTools.GetCallGraph, "methodName", symbolName);
            
            if (!response.Success)
            {
                return new AccuracyTestResult(
                    TestName: $"GetCallGraph - {symbolName}",
                    SymbolName: symbolName,
                    McpTool: "GetCallGraph",
                    Passed: false,
                    ErrorMessage: "MCP call failed"
                );
            }
            
            var actual = response.Data;
            
            // Validate method name
            if (actual.Method.Name != expected.Method.Name)
            {
                return new AccuracyTestResult(
                    TestName: $"GetCallGraph - {symbolName}",
                    SymbolName: symbolName,
                    McpTool: "GetCallGraph",
                    Passed: false,
                    ErrorMessage: $"Method name mismatch. Expected: {expected.Method.Name}, Actual: {actual.Method.Name}",
                    ExpectedResult: expected,
                    ActualResult: actual
                );
            }
            
            // Validate caller and callee counts
            if (actual.Callers.Length != expected.Callers.Length)
            {
                return new AccuracyTestResult(
                    TestName: $"GetCallGraph - {symbolName}",
                    SymbolName: symbolName,
                    McpTool: "GetCallGraph",
                    Passed: false,
                    ErrorMessage: $"Callers count mismatch. Expected: {expected.Callers.Length}, Actual: {actual.Callers.Length}",
                    ExpectedResult: expected,
                    ActualResult: actual
                );
            }
            
            if (actual.Callees.Length != expected.Callees.Length)
            {
                return new AccuracyTestResult(
                    TestName: $"GetCallGraph - {symbolName}",
                    SymbolName: symbolName,
                    McpTool: "GetCallGraph",
                    Passed: false,
                    ErrorMessage: $"Callees count mismatch. Expected: {expected.Callees.Length}, Actual: {actual.Callees.Length}",
                    ExpectedResult: expected,
                    ActualResult: actual
                );
            }
            
            return new AccuracyTestResult(
                TestName: $"GetCallGraph - {symbolName}",
                SymbolName: symbolName,
                McpTool: "GetCallGraph",
                Passed: true
            );
        }
        catch (Exception ex)
        {
            return new AccuracyTestResult(
                TestName: $"GetCallGraph - {symbolName}",
                SymbolName: symbolName,
                McpTool: "GetCallGraph",
                Passed: false,
                ErrorMessage: $"Exception: {ex.Message}"
            );
        }
    }
    
    private async Task<AccuracyTestResult> ValidateGetTypeHierarchyAsync(string symbolName, ExpectedGetTypeHierarchyResult expected)
    {
        try
        {
            var response = await _mcpClient.CallTool<GetTypeHierarchyResponse>(
                McpTools.GetTypeHierarchy, "typeName", symbolName);
            
            if (!response.Success)
            {
                return new AccuracyTestResult(
                    TestName: $"GetTypeHierarchy - {symbolName}",
                    SymbolName: symbolName,
                    McpTool: "GetTypeHierarchy",
                    Passed: false,
                    ErrorMessage: "MCP call failed"
                );
            }
            
            var actual = response.Data;
            
            // Validate type name
            if (actual.Type.Name != expected.Type.Name)
            {
                return new AccuracyTestResult(
                    TestName: $"GetTypeHierarchy - {symbolName}",
                    SymbolName: symbolName,
                    McpTool: "GetTypeHierarchy",
                    Passed: false,
                    ErrorMessage: $"Type name mismatch. Expected: {expected.Type.Name}, Actual: {actual.Type.Name}",
                    ExpectedResult: expected,
                    ActualResult: actual
                );
            }
            
            // Validate hierarchy counts
            if (actual.BaseTypes.Length != expected.BaseTypes.Length)
            {
                return new AccuracyTestResult(
                    TestName: $"GetTypeHierarchy - {symbolName}",
                    SymbolName: symbolName,
                    McpTool: "GetTypeHierarchy",
                    Passed: false,
                    ErrorMessage: $"BaseTypes count mismatch. Expected: {expected.BaseTypes.Length}, Actual: {actual.BaseTypes.Length}",
                    ExpectedResult: expected,
                    ActualResult: actual
                );
            }
            
            if (actual.DerivedTypes.Length != expected.DerivedTypes.Length)
            {
                return new AccuracyTestResult(
                    TestName: $"GetTypeHierarchy - {symbolName}",
                    SymbolName: symbolName,
                    McpTool: "GetTypeHierarchy",
                    Passed: false,
                    ErrorMessage: $"DerivedTypes count mismatch. Expected: {expected.DerivedTypes.Length}, Actual: {actual.DerivedTypes.Length}",
                    ExpectedResult: expected,
                    ActualResult: actual
                );
            }
            
            return new AccuracyTestResult(
                TestName: $"GetTypeHierarchy - {symbolName}",
                SymbolName: symbolName,
                McpTool: "GetTypeHierarchy",
                Passed: true
            );
        }
        catch (Exception ex)
        {
            return new AccuracyTestResult(
                TestName: $"GetTypeHierarchy - {symbolName}",
                SymbolName: symbolName,
                McpTool: "GetTypeHierarchy",
                Passed: false,
                ErrorMessage: $"Exception: {ex.Message}"
            );
        }
    }
    
    private async Task<AccuracyTestResult> ValidateAnalyzeDependenciesAsync(string symbolName, ExpectedAnalyzeDependenciesResult expected)
    {
        try
        {
            var response = await _mcpClient.CallTool<AnalyzeDependenciesResponse>(
                McpTools.AnalyzeDependencies, 
                new { target = symbolName, targetType = expected.TargetType });
            
            if (!response.Success)
            {
                return new AccuracyTestResult(
                    TestName: $"AnalyzeDependencies - {symbolName}",
                    SymbolName: symbolName,
                    McpTool: "AnalyzeDependencies",
                    Passed: false,
                    ErrorMessage: "MCP call failed"
                );
            }
            
            var actual = response.Data;
            
            // Validate target name
            if (actual.Target != expected.Target)
            {
                return new AccuracyTestResult(
                    TestName: $"AnalyzeDependencies - {symbolName}",
                    SymbolName: symbolName,
                    McpTool: "AnalyzeDependencies",
                    Passed: false,
                    ErrorMessage: $"Target mismatch. Expected: {expected.Target}, Actual: {actual.Target}",
                    ExpectedResult: expected,
                    ActualResult: actual
                );
            }
            
            // Validate dependency counts
            if (actual.Dependencies.Length != expected.Dependencies.Length)
            {
                return new AccuracyTestResult(
                    TestName: $"AnalyzeDependencies - {symbolName}",
                    SymbolName: symbolName,
                    McpTool: "AnalyzeDependencies",
                    Passed: false,
                    ErrorMessage: $"Dependencies count mismatch. Expected: {expected.Dependencies.Length}, Actual: {actual.Dependencies.Length}",
                    ExpectedResult: expected,
                    ActualResult: actual
                );
            }
            
            if (actual.Dependents.Length != expected.Dependents.Length)
            {
                return new AccuracyTestResult(
                    TestName: $"AnalyzeDependencies - {symbolName}",
                    SymbolName: symbolName,
                    McpTool: "AnalyzeDependencies",
                    Passed: false,
                    ErrorMessage: $"Dependents count mismatch. Expected: {expected.Dependents.Length}, Actual: {actual.Dependents.Length}",
                    ExpectedResult: expected,
                    ActualResult: actual
                );
            }
            
            return new AccuracyTestResult(
                TestName: $"AnalyzeDependencies - {symbolName}",
                SymbolName: symbolName,
                McpTool: "AnalyzeDependencies",
                Passed: true
            );
        }
        catch (Exception ex)
        {
            return new AccuracyTestResult(
                TestName: $"AnalyzeDependencies - {symbolName}",
                SymbolName: symbolName,
                McpTool: "AnalyzeDependencies",
                Passed: false,
                ErrorMessage: $"Exception: {ex.Message}"
            );
        }
    }
    
    private async Task<AccuracyTestResult> ValidateFindImplementationsAsync(string symbolName, ExpectedFindImplementationsResult expected)
    {
        try
        {
            var response = await _mcpClient.CallTool<FindImplementationsResponse>(
                McpTools.FindImplementations, "interfaceName", symbolName);
            
            if (!response.Success)
            {
                return new AccuracyTestResult(
                    TestName: $"FindImplementations - {symbolName}",
                    SymbolName: symbolName,
                    McpTool: "FindImplementations",
                    Passed: false,
                    ErrorMessage: "MCP call failed"
                );
            }
            
            var actual = response.Data;
            
            // Validate interface name
            if (actual.Interface.Name != expected.Interface.Name)
            {
                return new AccuracyTestResult(
                    TestName: $"FindImplementations - {symbolName}",
                    SymbolName: symbolName,
                    McpTool: "FindImplementations",
                    Passed: false,
                    ErrorMessage: $"Interface name mismatch. Expected: {expected.Interface.Name}, Actual: {actual.Interface.Name}",
                    ExpectedResult: expected,
                    ActualResult: actual
                );
            }
            
            // Validate implementation count
            if (actual.TotalCount != expected.TotalCount)
            {
                return new AccuracyTestResult(
                    TestName: $"FindImplementations - {symbolName}",
                    SymbolName: symbolName,
                    McpTool: "FindImplementations",
                    Passed: false,
                    ErrorMessage: $"Implementation count mismatch. Expected: {expected.TotalCount}, Actual: {actual.TotalCount}",
                    ExpectedResult: expected,
                    ActualResult: actual
                );
            }
            
            if (actual.Implementations.Length != expected.Implementations.Length)
            {
                return new AccuracyTestResult(
                    TestName: $"FindImplementations - {symbolName}",
                    SymbolName: symbolName,
                    McpTool: "FindImplementations",
                    Passed: false,
                    ErrorMessage: $"Implementations array length mismatch. Expected: {expected.Implementations.Length}, Actual: {actual.Implementations.Length}",
                    ExpectedResult: expected,
                    ActualResult: actual
                );
            }
            
            return new AccuracyTestResult(
                TestName: $"FindImplementations - {symbolName}",
                SymbolName: symbolName,
                McpTool: "FindImplementations",
                Passed: true
            );
        }
        catch (Exception ex)
        {
            return new AccuracyTestResult(
                TestName: $"FindImplementations - {symbolName}",
                SymbolName: symbolName,
                McpTool: "FindImplementations",
                Passed: false,
                ErrorMessage: $"Exception: {ex.Message}"
            );
        }
    }
}

/// <summary>
/// DTO for FindReferences response matching the expected format
/// </summary>
public record FindReferencesResponseDto(
    ReferenceDto[] references,
    int totalCount
);

public record ReferenceDto(
    string filePath,
    int line,
    int column,
    string codeSnippet,
    string usageKind
);