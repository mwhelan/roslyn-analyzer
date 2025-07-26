using FluentAssertions;
using ModelContextProtocol.Client;
using Tests.Component.RoslynAnalyzer.TestFramework;
using Tests.Component.RoslynAnalyzer.TestFramework.Mcp;
using Xunit.Abstractions;

namespace Tests.Component.RoslynAnalyzer.Accuracy;

/// <summary>
/// Comprehensive accuracy tests for MCP endpoints using TestAssets.CustomersApi as reference codebase
/// These tests validate that MCP tools return accurate and expected results for known code patterns
/// </summary>
public sealed class CustomersApiAccuracyTests : ComponentTestsFor<IMcpClient>
{
    private readonly ITestOutputHelper _output;
    
    public CustomersApiAccuracyTests(AssemblyFixture assemblyFixture, ITestOutputHelper output) : base(assemblyFixture)
    {
        _output = output;
    }

    [Fact]
    public async Task GivenCustomersApiCodebase_WhenRunningComprehensiveAccuracyTests_ThenShouldAchieveHighAccuracyRate()
    {
        // Arrange: Ensure CustomersApi is indexed in the database
        await IndexCustomersApiCodebaseAsync();
        
        var validator = new McpAccuracyValidator(SUT);
        
        // Act: Run comprehensive accuracy validation
        var report = await validator.ValidateAllMcpToolsAsync();
        
        // Assert: Should achieve at least 85% accuracy across all tests
        report.SuccessRate.Should().BeGreaterThan(85.0, 
            because: "MCP tools should be highly accurate for known code patterns");
        
        // Log detailed report for analysis
        _output.WriteLine(report.GetDetailedReport());
    }
    
    [Fact] 
    public async Task GivenCustomerEntity_WhenFindingReferences_ThenShouldFindAllUsagesAcrossLayers()
    {
        // Arrange: Ensure CustomersApi is indexed
        await IndexCustomersApiCodebaseAsync();
        
        var validator = new McpAccuracyValidator(SUT);
        var analyzer = new CustomersApiStaticAnalyzer();
        var scenarios = analyzer.GenerateCustomerEntityScenarios();
        var customerScenario = scenarios.First(s => s.SymbolName == "Customer");
        
        // Act: Validate FindReferences for Customer entity
        var results = await validator.ValidateScenarioAsync(customerScenario);
        var findReferencesResult = results.FirstOrDefault(r => r.McpTool == "FindReferences");
        
        // Assert: Should accurately find Customer references
        findReferencesResult.Should().NotBeNull();
        findReferencesResult!.Passed.Should().BeTrue(
            because: "Customer entity references should be accurately detected across all layers");
    }
    
    [Fact]
    public async Task GivenICustomerServiceInterface_WhenFindingImplementations_ThenShouldFindCustomerService()
    {
        // Arrange: Ensure CustomersApi is indexed
        await IndexCustomersApiCodebaseAsync();
        
        var validator = new McpAccuracyValidator(SUT);
        var analyzer = new CustomersApiStaticAnalyzer();
        var scenarios = analyzer.GenerateInterfaceImplementationScenarios();
        var interfaceScenario = scenarios.First(s => s.SymbolName == "ICustomerService");
        
        // Act: Validate FindImplementations for ICustomerService
        var results = await validator.ValidateScenarioAsync(interfaceScenario);
        var findImplementationsResult = results.FirstOrDefault(r => r.McpTool == "FindImplementations");
        
        // Assert: Should find CustomerService implementation
        findImplementationsResult.Should().NotBeNull();
        findImplementationsResult!.Passed.Should().BeTrue(
            because: "Interface implementations should be accurately detected");
    }
    
    [Fact]
    public async Task GivenCustomerControllerCreateMethod_WhenGettingCallGraph_ThenShouldShowServiceLayerCalls()
    {
        // Arrange: Ensure CustomersApi is indexed
        await IndexCustomersApiCodebaseAsync();
        
        var validator = new McpAccuracyValidator(SUT);
        var analyzer = new CustomersApiStaticAnalyzer();
        var scenarios = analyzer.GenerateControllerScenarios();
        var controllerScenario = scenarios.First(s => s.SymbolName == "CustomerController");
        
        // Act: Validate GetCallGraph for controller
        var results = await validator.ValidateScenarioAsync(controllerScenario);
        var callGraphResult = results.FirstOrDefault(r => r.McpTool == "GetCallGraph");
        
        // Assert: Should show calls to service layer
        callGraphResult.Should().NotBeNull();
        callGraphResult!.Passed.Should().BeTrue(
            because: "Controller method call graphs should accurately show service layer dependencies");
    }
    
    [Fact]
    public async Task GivenCustomerIdValueObject_WhenAnalyzingTypeHierarchy_ThenShouldShowValueOfInheritance()
    {
        // Arrange: Ensure CustomersApi is indexed
        await IndexCustomersApiCodebaseAsync();
        
        var validator = new McpAccuracyValidator(SUT);
        var analyzer = new CustomersApiStaticAnalyzer();
        var scenarios = analyzer.GenerateValueObjectScenarios();
        var valueObjectScenario = scenarios.First(s => s.SymbolName == "CustomerId");
        
        // Act: Validate GetTypeHierarchy for CustomerId
        var results = await validator.ValidateScenarioAsync(valueObjectScenario);
        var typeHierarchyResult = results.FirstOrDefault(r => r.McpTool == "GetTypeHierarchy");
        
        // Assert: Should show ValueOf inheritance
        typeHierarchyResult.Should().NotBeNull();
        typeHierarchyResult!.Passed.Should().BeTrue(
            because: "Value object inheritance hierarchies should be accurately detected");
    }
    
    [Fact]
    public async Task GivenCreateAsyncMethod_WhenAnalyzingDependencies_ThenShouldShowComplexDependencyGraph()
    {
        // Arrange: Ensure CustomersApi is indexed  
        await IndexCustomersApiCodebaseAsync();
        
        var validator = new McpAccuracyValidator(SUT);
        var analyzer = new CustomersApiStaticAnalyzer();
        var scenarios = analyzer.GenerateServiceLayerScenarios();
        var serviceScenario = scenarios.First(s => s.SymbolName == "CreateAsync");
        
        // Act: Validate AnalyzeDependencies for service method
        var results = await validator.ValidateScenarioAsync(serviceScenario);
        var dependenciesResult = results.FirstOrDefault(r => r.McpTool == "AnalyzeDependencies");
        
        // Assert: Should show complex dependency relationships
        dependenciesResult.Should().NotBeNull();
        dependenciesResult!.Passed.Should().BeTrue(
            because: "Service method dependencies should be accurately analyzed");
    }
    
    [Fact]
    public async Task GivenToCustomerExtensionMethod_WhenFindingReferences_ThenShouldFindAllMapperUsages()
    {
        // Arrange: Ensure CustomersApi is indexed
        await IndexCustomersApiCodebaseAsync();
        
        var validator = new McpAccuracyValidator(SUT);
        var analyzer = new CustomersApiStaticAnalyzer();
        var scenarios = analyzer.GenerateExtensionMethodScenarios();
        var extensionScenario = scenarios.First(s => s.SymbolName == "ToCustomer");
        
        // Act: Validate FindReferences for extension method
        var results = await validator.ValidateScenarioAsync(extensionScenario);
        var findReferencesResult = results.FirstOrDefault(r => r.McpTool == "FindReferences");
        
        // Assert: Should find all mapper usages
        findReferencesResult.Should().NotBeNull();
        findReferencesResult!.Passed.Should().BeTrue(
            because: "Extension method usages should be accurately tracked across mappers");
    }
    
    /// <summary>
    /// Ensures the TestAssets.CustomersApi codebase is properly indexed before running accuracy tests
    /// </summary>
    private async Task IndexCustomersApiCodebaseAsync()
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
        
        _output.WriteLine("CustomersApi indexing completed successfully");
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