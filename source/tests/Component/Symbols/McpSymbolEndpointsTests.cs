using System.Net.Http.Json;
using FluentAssertions;
using RoslynAnalyzer.Application.Symbols.InitializeIndex;
using RoslynAnalyzer.McpServer.Endpoints.Symbols;
using Tests.Component.RoslynAnalyzer.TestFramework;

namespace Tests.Component.RoslynAnalyzer.Symbols;

public sealed class McpSymbolEndpointsTests : ComponentTestsFor<HttpClient>
{
    private readonly string _customersApiSolutionPath;

    public McpSymbolEndpointsTests(AssemblyFixture assemblyFixture) : base(assemblyFixture)
    {
        // Path to our test solution
        var currentDir = Directory.GetCurrentDirectory();
        var rootDir = FindRoslynAnalyzerRoot(currentDir);
        _customersApiSolutionPath = Path.Combine(
            rootDir, 
            "tests", 
            "TestAssets.CustomersApi", 
            "TestAssets.CustomersApi.sln");
    }

    private static string FindRoslynAnalyzerRoot(string startPath)
    {
        var current = new DirectoryInfo(startPath);
        while (current != null)
        {
            if (current.Name == "RoslynAnalyzer" && 
                Directory.Exists(Path.Combine(current.FullName, "source")))
            {
                return Path.Combine(current.FullName, "source");
            }
            current = current.Parent;
        }
        throw new InvalidOperationException("Could not find RoslynAnalyzer root directory");
    }

    [Fact]
    public async Task GivenSolutionIndexed_WhenFindReferences_ThenShouldReturnReferences()
    {
        // Given - Initialize the symbol index first
        await InitializeIndexAsync();

        // When - Find references to "CustomerService"
        var response = await SUT.GetAsync("/symbols/references?symbolName=CustomerService&symbolKind=Class");

        // Then - Should return references
        response.Should().BeSuccessful();
        var content = await response.Content.ReadAsStringAsync();
        content.Should().Contain("references");
        content.Should().Contain("totalCount");
    }

    [Fact]
    public async Task GivenSolutionIndexed_WhenGetTypeHierarchy_ThenShouldReturnHierarchy()
    {
        // Given - Initialize the symbol index first
        await InitializeIndexAsync();

        // When - Get type hierarchy for "CustomerService"
        var response = await SUT.GetAsync("/symbols/hierarchy?typeName=CustomerService&direction=Both&includeInterfaces=true");

        // Then - Should return hierarchy information
        response.Should().BeSuccessful();
        var content = await response.Content.ReadAsStringAsync();
        content.Should().Contain("type");
        content.Should().Contain("CustomerService");
    }

    [Fact]
    public async Task GivenSolutionIndexed_WhenGetCallGraph_ThenShouldReturnCallGraph()
    {
        // Given - Initialize the symbol index first
        await InitializeIndexAsync();

        // When - Get call graph for "CreateAsync" method
        var response = await SUT.GetAsync("/symbols/callgraph?methodName=CreateAsync&direction=Both&maxDepth=10");

        // Then - Should return call graph
        response.Should().BeSuccessful();
        var content = await response.Content.ReadAsStringAsync();
        content.Should().Contain("method");
        content.Should().Contain("callers");
        content.Should().Contain("callees");
    }

    [Fact]
    public async Task GivenSolutionIndexed_WhenFindImplementations_ThenShouldReturnImplementations()
    {
        // Given - Initialize the symbol index first
        await InitializeIndexAsync();

        // When - Find implementations of "ICustomerService"
        var response = await SUT.GetAsync("/symbols/implementations?interfaceName=ICustomerService&includeAbstractClasses=false");

        // Then - Should return implementations
        response.Should().BeSuccessful();
        var content = await response.Content.ReadAsStringAsync();
        content.Should().Contain("implementations");
        content.Should().Contain("totalCount");
    }

    [Fact]
    public async Task GivenSolutionIndexed_WhenAnalyzeDependencies_ThenShouldReturnDependencies()
    {
        // Given - Initialize the symbol index first
        await InitializeIndexAsync();

        // When - Analyze dependencies for "CustomerService"
        var response = await SUT.GetAsync("/symbols/dependencies?target=CustomerService&targetType=Class&includeDependents=true&includeDependencies=true");

        // Then - Should return dependency information
        response.Should().BeSuccessful();
        var content = await response.Content.ReadAsStringAsync();
        content.Should().Contain("dependencies");
        content.Should().Contain("dependents");
    }

    [Fact]
    public async Task WhenInitializeIndex_ThenShouldSucceed()
    {
        // When - Initialize index
        var request = new InitializeIndexRequest { SolutionPath = _customersApiSolutionPath };
        var response = await SUT.PostAsJsonAsync("/symbols/initialize", request);

        // Then - Should succeed
        response.Should().BeSuccessful();
        var result = await response.Content.ReadFromJsonAsync<InitializeIndexResponse>();
        result.Should().NotBeNull();
        result!.Success.Should().BeTrue();
        result.SymbolsIndexed.Should().BeGreaterThan(0);
    }

    private async Task InitializeIndexAsync()
    {
        var request = new InitializeIndexRequest { SolutionPath = _customersApiSolutionPath };
        var response = await SUT.PostAsJsonAsync("/symbols/initialize", request);
        
        if (!response.IsSuccessStatusCode)
        {
            var errorContent = await response.Content.ReadAsStringAsync();
            throw new Exception($"Initialization failed with status {response.StatusCode}: {errorContent}");
        }
        
        response.Should().BeSuccessful();
    }
}