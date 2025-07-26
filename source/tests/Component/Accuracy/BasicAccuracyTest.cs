using FluentAssertions;
using ModelContextProtocol.Client;
using Tests.Component.RoslynAnalyzer.TestFramework;
using Tests.Component.RoslynAnalyzer.TestFramework.Mcp;
using Xunit.Abstractions;

namespace Tests.Component.RoslynAnalyzer.Accuracy;

/// <summary>
/// Basic accuracy test to see what MCP responses look like with current data
/// </summary>
public sealed class BasicAccuracyTest : ComponentTestsFor<IMcpClient>
{
    private readonly ITestOutputHelper _output;
    
    public BasicAccuracyTest(AssemblyFixture assemblyFixture, ITestOutputHelper output) : base(assemblyFixture)
    {
        _output = output;
    }

    [Fact]
    public async Task GivenEmptyDatabase_WhenRunningAccuracyTests_ThenShouldShowDetailedReport()
    {
        // Arrange
        await IndexCustomersApiSolutionAsync();
        var validator = new McpAccuracyValidator(SUT);
        
        // Act: Run comprehensive accuracy validation
        var report = await validator.ValidateAllMcpToolsAsync();
        
        // Assert: Show detailed report (this will show us exactly what's happening)
        _output.WriteLine("=== ACCURACY TEST REPORT ===");
        _output.WriteLine(report.GetDetailedReport());
        _output.WriteLine("=== END REPORT ===");
        
        // For now, we expect low accuracy since the database is empty
        // The real value is in seeing what the MCP tools return
        report.Should().NotBeNull();
        report.Results.Should().NotBeEmpty();
    }
    
    private async Task IndexCustomersApiSolutionAsync()
    {
        _output.WriteLine("Starting CustomersApi indexing...");
        
        // Find the CustomersApi solution path
        var currentDirectory = Directory.GetCurrentDirectory();
        var solutionRoot = FindSolutionRoot(currentDirectory);
        var customersApiSolutionPath = Path.Combine(solutionRoot, "tests", "TestAssets.CustomersApi", "TestAssets.CustomersApi.sln");
        
        if (!File.Exists(customersApiSolutionPath))
        {
            throw new FileNotFoundException($"Could not find TestAssets.CustomersApi solution at: {customersApiSolutionPath}");
        }
        
        // Use the new IndexSolutionTool via MCP
        var response = await SUT.CallTool(
            McpTools.IndexSolution, 
            "solutionPath", 
            customersApiSolutionPath);
        
        if (!response.Success)
        {
            throw new InvalidOperationException($"Failed to index CustomersApi: {response.Body}");
        }
        
        _output.WriteLine($"CustomersApi indexing completed successfully: {response.Body}");
    }
    
    private string FindSolutionRoot(string startPath)
    {
        var directory = new DirectoryInfo(startPath);
        while (directory != null)
        {
            if (directory.GetFiles("RoslynAnalyzer.sln").Any())
            {
                return directory.FullName;
            }
            directory = directory.Parent;
        }
        throw new InvalidOperationException("Could not find solution root directory");
    }
}