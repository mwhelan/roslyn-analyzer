namespace Tests.Component.RoslynAnalyzer.TestFramework.Mcp;

/// <summary>
/// Strongly-typed MCP tool names to eliminate magic strings in tests.
/// Tool names match the method names in the MCP tool classes.
/// </summary>
public static class McpTools
{
    /// <summary>
    /// Find all references to a symbol in the codebase
    /// </summary>
    public const string FindReferences = "FindReferences";
    
    /// <summary>
    /// Get method call graph showing callers and callees for a specific method
    /// </summary>
    public const string GetCallGraph = "GetCallGraph";
    
    /// <summary>
    /// Get type hierarchy showing inheritance and interface relationships
    /// </summary>
    public const string GetTypeHierarchy = "GetTypeHierarchy";
    
    /// <summary>
    /// Analyze dependencies and dependents for a specific type or project
    /// </summary>
    public const string AnalyzeDependencies = "AnalyzeDependencies";
    
    /// <summary>
    /// Find all implementations of an interface or abstract class
    /// </summary>
    public const string FindImplementations = "FindImplementations";
    
    /// <summary>
    /// Index a .NET solution for code analysis
    /// </summary>
    public const string IndexSolution = "IndexSolution";
}