using FluentAssertions;
using Microsoft.CodeAnalysis;
using RoslynAnalyzer.Application.Abstractions.Data;
using RoslynAnalyzer.Application.Abstractions.Roslyn;
using RoslynAnalyzer.Domain.Model.Symbols;
using Tests.Integration.RoslynAnalyzer.TestFramework;

namespace Tests.Integration.RoslynAnalyzer.Symbols;

/// <summary>
/// Progressive integration tests that build complexity systematically to isolate failure points.
/// Tests the complete pipeline: Load → Analyze → Save at increasing complexity levels.
/// </summary>
public sealed class ProgressiveIntegrationTests : IntegrationTestsFor<ISymbolIndexRepository>
{
    private readonly ISolutionLoader _solutionLoader;
    private readonly ISolutionAnalyzer _solutionAnalyzer;
    private readonly string _customersApiSolutionPath;

    public ProgressiveIntegrationTests(AssemblyFixture assemblyFixture) : base(assemblyFixture)
    {
        _solutionLoader = Resolve<ISolutionLoader>();
        _solutionAnalyzer = Resolve<ISolutionAnalyzer>();
        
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
    public async Task GivenSingleDocument_WhenAnalyzeAndSave_ThenShouldSucceed()
    {
        // Given - Load solution and get just one document
        var solution = await _solutionLoader.LoadSolutionAsync(_customersApiSolutionPath);
        var firstProject = solution.Projects.First();
        var firstDocument = firstProject.Documents.First();
        
        // When - Analyze just one document
        var analysisResult = await _solutionAnalyzer.AnalyzeDocumentsAsync([firstDocument], firstProject.Id.ToString());
        
        // Validate the analysis
        var validation = analysisResult.Validate();
        validation.IsValid.Should().BeTrue($"Single document analysis should be valid. Errors: {string.Join(", ", validation.Errors)}");
        
        // Save to repository
        await SUT.SaveAsync(analysisResult);
        
        // Then - Should succeed
        analysisResult.GetTotalSymbolCount().Should().BeGreaterThan(0, "Should find at least one symbol");
    }

    [Fact]
    public async Task GivenTwoDocuments_WhenAnalyzeAndSave_ThenShouldSucceed()
    {
        // Given - Load solution and get two documents
        var solution = await _solutionLoader.LoadSolutionAsync(_customersApiSolutionPath);
        var firstProject = solution.Projects.First();
        var twoDocuments = firstProject.Documents.Take(2);
        
        // When - Analyze two documents
        var analysisResult = await _solutionAnalyzer.AnalyzeDocumentsAsync(twoDocuments, firstProject.Id.ToString());
        
        // Validate the analysis
        var validation = analysisResult.Validate();
        validation.IsValid.Should().BeTrue($"Two document analysis should be valid. Errors: {string.Join(", ", validation.Errors)}");
        
        // Save to repository
        await SUT.SaveAsync(analysisResult);
        
        // Then - Should succeed
        analysisResult.GetTotalSymbolCount().Should().BeGreaterThan(0, "Should find symbols in two documents");
    }

    [Fact]
    public async Task GivenSingleProject_WhenAnalyzeAndSave_ThenShouldSucceed()
    {
        // Given - Load solution and get one project
        var solution = await _solutionLoader.LoadSolutionAsync(_customersApiSolutionPath);
        var firstProject = solution.Projects.First();
        
        // When - Analyze entire project
        var analysisResult = await _solutionAnalyzer.AnalyzeProjectAsync(firstProject);
        
        // Validate the analysis
        var validation = analysisResult.Validate();
        validation.IsValid.Should().BeTrue($"Project analysis should be valid. Errors: {string.Join(", ", validation.Errors)}");
        
        // Save to repository
        await SUT.SaveAsync(analysisResult);
        
        // Then - Should succeed
        analysisResult.GetTotalSymbolCount().Should().BeGreaterThan(0, "Should find symbols in project");
    }

    [Fact]
    public async Task GivenTwoProjects_WhenAnalyzeAndSave_ThenShouldSucceed()
    {
        // Given - Load solution and get two projects
        var solution = await _solutionLoader.LoadSolutionAsync(_customersApiSolutionPath);
        var twoProjects = solution.Projects.Take(2);
        
        var analysisResult = new AnalysisResult();
        
        // When - Analyze two projects and merge results
        foreach (var project in twoProjects)
        {
            var projectResult = await _solutionAnalyzer.AnalyzeProjectAsync(project);
            analysisResult.Merge(projectResult);
        }
        
        // Validate the analysis
        var validation = analysisResult.Validate();
        validation.IsValid.Should().BeTrue($"Two project analysis should be valid. Errors: {string.Join(", ", validation.Errors)}");
        
        // Save to repository
        await SUT.SaveAsync(analysisResult);
        
        // Then - Should succeed
        analysisResult.GetTotalSymbolCount().Should().BeGreaterThan(0, "Should find symbols in two projects");
    }

    [Fact]
    public async Task GivenFullSolution_WhenAnalyzeAndSave_ThenShouldSucceed()
    {
        // Given - Load complete solution
        var solution = await _solutionLoader.LoadSolutionAsync(_customersApiSolutionPath);
        
        // When - Analyze entire solution
        var analysisResult = await _solutionAnalyzer.AnalyzeSolutionAsync(solution);
        
        // Validate the analysis
        var validation = analysisResult.Validate();
        validation.IsValid.Should().BeTrue($"Full solution analysis should be valid. Errors: {string.Join(", ", validation.Errors)}");
        
        // Log analysis statistics for debugging
        var symbolCount = analysisResult.GetTotalSymbolCount();
        var referenceCount = analysisResult.GetTotalReferenceCount();
        
        // Save to repository
        await SUT.SaveAsync(analysisResult);
        
        // Then - Should succeed
        symbolCount.Should().BeGreaterThan(0, "Should find symbols in full solution");
        referenceCount.Should().BeGreaterThan(0, "Should find references in full solution");
    }
}