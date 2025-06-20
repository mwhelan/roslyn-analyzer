# Roslyn MCP Server - Technical Design Document

## Table of Contents
1. [Original Specification](#original-specification)
2. [Technical Implementation Design](#technical-implementation-design)
3. [Persistence Strategy](#persistence-strategy)
4. [Clean Architecture](#clean-architecture)
5. [Performance Optimization](#performance-optimization)
6. [Technology Stack](#technology-stack)

---

# Original Specification

## Overview

This specification defines a Model Context Protocol (MCP) server that leverages Roslyn compiler APIs to provide semantic code analysis capabilities for LLMs working with ASP.NET 8 applications. The server would provide real-time, accurate code intelligence without requiring manual parsing or multiple file reads.

## Goals

1. **Reduce context window usage** by providing focused, semantic queries
2. **Improve accuracy** through compiler-level understanding
3. **Enable complex refactoring** with confidence
4. **Accelerate code navigation** and understanding
5. **Support architectural analysis** at scale

## MoSCoW Framework Specification

### Must Have

These endpoints provide core functionality that would immediately improve LLM effectiveness.

#### 1. Find Symbol References
**Endpoint**: `findReferences`
**Description**: Find all references to a specific symbol (class, method, property, etc.)
**Input**:
```json
{
  symbolName: string;
  symbolKind?: "Class" | "Interface" | "Method" | "Property" | "Field" | "All";
  projectScope?: string; // Limit to specific project
}
```
**Response**:
```json
{
  references: Array<{
    filePath: string;
    line: number;
    column: number;
    codeSnippet: string;
    usageKind: "Declaration" | "Read" | "Write" | "Call" | "Implementation";
  }>;
  totalCount: number;
}
```
**Why Useful**: Currently requires multiple grep/read operations. This would instantly show all usages, enabling safe refactoring and impact analysis.

#### 2. Get Type Hierarchy
**Endpoint**: `getTypeHierarchy`
**Description**: Get inheritance hierarchy and interface implementations
**Input**:
```json
{
  typeName: string;
  direction: "BaseTypes" | "DerivedTypes" | "Both";
  includeInterfaces: boolean;
}
```
**Response**:
```json
{
  type: {
    name: string;
    filePath: string;
    line: number;
  };
  baseTypes: Array<TypeInfo>;
  derivedTypes: Array<TypeInfo>;
  implementedInterfaces: Array<TypeInfo>;
  interfaceImplementations: Array<TypeInfo>; // For interfaces
}
```
**Why Useful**: Essential for understanding polymorphism, finding all implementations of an interface, and navigating complex inheritance structures.

#### 3. Get Method Call Graph
**Endpoint**: `getCallGraph`
**Description**: Trace method calls to understand execution flow
**Input**:
```json
{
  methodName: string;
  className: string;
  direction: "Callers" | "Callees" | "Both";
  maxDepth: number;
}
```
**Response**:
```json
{
  method: MethodInfo;
  callers: Array<{
    method: MethodInfo;
    callSites: Array<Location>;
  }>;
  callees: Array<{
    method: MethodInfo;
    callSites: Array<Location>;
  }>;
}
```
**Why Useful**: Critical for understanding execution flows, creating sequence diagrams, and impact analysis.

#### 4. Analyze Dependencies
**Endpoint**: `analyzeDependencies`
**Description**: Get all dependencies of a class or namespace
**Input**:
```json
{
  target: string; // Class or namespace
  targetType: "Class" | "Namespace";
  includeDependents: boolean; // What depends on this
  includeDependencies: boolean; // What this depends on
}
```
**Response**:
```json
{
  target: string;
  dependencies: Array<{
    name: string;
    kind: "Class" | "Interface" | "Enum" | "Namespace";
    filePath: string;
    usageCount: number;
  }>;
  dependents: Array<DependencyInfo>;
}
```
**Why Useful**: Helps understand coupling, plan refactoring, and identify architectural boundaries.

#### 5. Find Implementations
**Endpoint**: `findImplementations`
**Description**: Find all implementations of an interface or abstract class
**Input**:
```json
{
  interfaceName: string;
  includeAbstractClasses: boolean;
}
```
**Response**:
```json
{
  interface: TypeInfo;
  implementations: Array<{
    type: TypeInfo;
    isPartial: boolean;
    implementsExplicitly: boolean;
    missingMembers: Array<string>;
  }>;
}
```
**Why Useful**: Essential for dependency injection analysis, finding concrete types, and understanding polymorphic behavior.

### Should Have

These endpoints would significantly enhance capabilities but aren't critical for basic operation.

#### 6. Get Controller Routes
**Endpoint**: `getControllerRoutes`
**Description**: Extract all HTTP routes from controllers
**Input**:
```json
{
  controllerName?: string; // Optional filter
  includeMiddleware: boolean;
}
```
**Response**:
```json
{
  routes: Array<{
    controller: string;
    action: string;
    httpMethod: string;
    routeTemplate: string;
    parameters: Array<ParameterInfo>;
    middleware: Array<string>;
    filePath: string;
    line: number;
  }>;
}
```
**Why Useful**: Quickly understand API surface, generate documentation, and trace request flows.

#### 7. Analyze Data Flow
**Endpoint**: `analyzeDataFlow`
**Description**: Track how data flows through methods
**Input**:
```json
{
  variableName: string;
  methodScope: string;
  className: string;
}
```
**Response**:
```json
{
  variable: VariableInfo;
  assignments: Array<Location>;
  reads: Array<Location>;
  transformations: Array<{
    location: Location;
    operation: string;
  }>;
  escapes: Array<{
    method: string;
    parameter: string;
  }>;
}
```
**Why Useful**: Helps understand data transformations, identify potential null references, and track state changes.

#### 8. Get Semantic Diagnostics
**Endpoint**: `getSemanticDiagnostics`
**Description**: Get compiler errors and warnings with context
**Input**:
```json
{
  filePath?: string;
  severity?: "Error" | "Warning" | "Info" | "All";
  includeSuppressions: boolean;
}
```
**Response**:
```json
{
  diagnostics: Array<{
    id: string;
    message: string;
    severity: string;
    filePath: string;
    line: number;
    column: number;
    endLine: number;
    endColumn: number;
    suggestedFixes: Array<CodeFix>;
  }>;
}
```
**Why Useful**: Proactively identify issues, understand compilation errors, and suggest fixes.

#### 9. Extract Method Signature
**Endpoint**: `extractMethodSignatures`
**Description**: Get detailed method signatures with XML documentation
**Input**:
```json
{
  className: string;
  includePrivate: boolean;
  includeInherited: boolean;
}
```
**Response**:
```json
{
  methods: Array<{
    name: string;
    returnType: string;
    parameters: Array<{
      name: string;
      type: string;
      defaultValue?: string;
      attributes: Array<string>;
    }>;
    genericParameters: Array<string>;
    attributes: Array<string>;
    xmlDocumentation: {
      summary: string;
      parameters: Record<string, string>;
      returns: string;
    };
    accessibility: string;
    isAsync: boolean;
    isStatic: boolean;
  }>;
}
```
**Why Useful**: Generate accurate API documentation, understand method contracts, and plan method calls.

#### 10. Find Attribute Usages
**Endpoint**: `findAttributeUsages`
**Description**: Find all usages of specific attributes
**Input**:
```json
{
  attributeName: string;
  includeParameters: boolean;
}
```
**Response**:
```json
{
  usages: Array<{
    targetKind: "Class" | "Method" | "Property" | "Parameter" | "Field";
    targetName: string;
    filePath: string;
    line: number;
    attributeArguments: Record<string, any>;
  }>;
}
```
**Why Useful**: Essential for ASP.NET APIs to find authorized endpoints, validate request filters, and understand cross-cutting concerns.

### Could Have

These are nice-to-have features that would add value but could be deferred.

#### 11. Generate Sequence Diagram
**Endpoint**: `generateSequenceDiagram`
**Description**: Auto-generate mermaid sequence diagrams from code
**Input**:
```json
{
  entryPoint: {
    controller: string;
    action: string;
  };
  maxDepth: number;
  includeExternalCalls: boolean;
}
```
**Response**:
```json
{
  mermaidDiagram: string;
  participants: Array<string>;
  interactions: Array<{
    from: string;
    to: string;
    message: string;
    isAsync: boolean;
  }>;
}
```
**Why Useful**: Automatically document flows without manual analysis.

#### 12. Analyze Code Metrics
**Endpoint**: `analyzeMetrics`
**Description**: Calculate complexity metrics
**Input**:
```json
{
  scope: "Method" | "Class" | "Namespace";
  target: string;
}
```
**Response**:
```json
{
  cyclomaticComplexity: number;
  linesOfCode: number;
  maintainabilityIndex: number;
  depthOfInheritance: number;
  classCoupling: number;
  suggestions: Array<string>;
}
```
**Why Useful**: Identify refactoring candidates and complexity hotspots.

#### 13. Find Similar Code
**Endpoint**: `findSimilarCode`
**Description**: Find structurally similar code patterns
**Input**:
```json
{
  codePattern: string;
  similarity: number; // 0-100
  scope?: string; // Project/namespace
}
```
**Response**:
```json
{
  matches: Array<{
    filePath: string;
    line: number;
    code: string;
    similarity: number;
    differences: Array<string>;
  }>;
}
```
**Why Useful**: Identify duplication, find patterns for refactoring.

#### 14. Get Project Dependencies
**Endpoint**: `getProjectDependencies`
**Description**: Analyze NuGet and project references
**Input**:
```json
{
  projectName: string;
  includeTransitive: boolean;
}
```
**Response**:
```json
{
  projectReferences: Array<ProjectInfo>;
  packageReferences: Array<{
    name: string;
    version: string;
    targetFramework: string;
  }>;
  transitiveReferences: Array<PackageInfo>;
}
```
**Why Useful**: Understand external dependencies, version conflicts.

#### 15. Suggest Refactorings
**Endpoint**: `suggestRefactorings`
**Description**: AI-powered refactoring suggestions
**Input**:
```json
{
  filePath: string;
  refactoringTypes: Array<"ExtractMethod" | "ExtractInterface" | "InlineMethod" | "RenameSymbol">;
}
```
**Response**:
```json
{
  suggestions: Array<{
    type: string;
    description: string;
    location: Location;
    preview: {
      before: string;
      after: string;
    };
  }>;
}
```
**Why Useful**: Proactive code improvement suggestions.

## Technical Architecture

### Core Components

1. **Roslyn Workspace Service**
   - Maintains solution/project model
   - Handles file watching and incremental updates
   - Manages compilation state

2. **Symbol Index**
   - Pre-computed symbol database
   - Fast lookup for common queries
   - Incremental updates on file changes

3. **Cache Layer**
   - LRU cache for expensive operations
   - Invalidation on file changes
   - Configurable TTL

4. **Query Engine**
   - Parallel query execution
   - Result pagination
   - Query optimization

### Performance Considerations

1. **Lazy Loading**: Load projects on-demand
2. **Incremental Compilation**: Only recompile changed files
3. **Result Streaming**: Stream large results
4. **Background Indexing**: Pre-compute common queries
5. **Memory Management**: Configurable memory limits

### Error Handling

All endpoints should return consistent error responses:
```json
{
  error: {
    code: string;
    message: string;
    details?: any;
  };
}
```

Common error codes:
- `SYMBOL_NOT_FOUND`
- `PROJECT_NOT_LOADED`
- `COMPILATION_ERROR`
- `TIMEOUT`
- `INVALID_INPUT`

## Implementation Phases

### Phase 1 (MVP)
- Must Have endpoints 1-5
- Basic caching
- Single project support

### Phase 2 (Enhanced)
- Should Have endpoints 6-10
- Multi-project support
- Advanced caching

### Phase 3 (Complete)
- Could Have endpoints 11-15
- Performance optimizations
- Full solution analysis

## Benefits Over Current Approach

1. **Accuracy**: Compiler-verified information vs. text matching
2. **Speed**: Single query vs. multiple file operations
3. **Context Efficiency**: Focused results vs. entire file contents
4. **Reliability**: Handles partial code, syntax errors gracefully
5. **Intelligence**: Semantic understanding vs. pattern matching

## Integration with Existing Tools

The Roslyn MCP would complement, not replace, existing tools:
- **File operations**: Still use Read/Write for content
- **Quick searches**: Grep for simple text finding
- **Roslyn MCP**: For semantic understanding and relationships

## Future Enhancements

1. **Real-time collaboration**: Share analysis between LLM sessions
2. **Learning system**: Track common queries for optimization
3. **Custom analyzers**: Project-specific rules and patterns
4. **Integration with build**: Leverage MSBuild information
5. **Cross-language support**: Extend to F#, VB.NET

---

# Technical Implementation Design

## Two-Mode Analysis Architecture

The RoslynAnalyzer MCP server operates in two distinct modes to balance performance with accuracy:

### Mode 1: Expensive Analysis Flow (Write-Heavy)
This mode performs comprehensive Roslyn semantic analysis and persists results to the database:

1. **Initialization**: `RoslynIndexingService.InitializeIndexAsync()` loads the solution
2. **Analysis**: Roslyn compiler APIs extract semantic information:
   - Symbol declarations (classes, methods, properties)
   - Symbol references (all usage locations)
   - Call relationships (method caller/callee graphs)
   - Type hierarchies (inheritance and interface implementations)
   - Dependencies between namespaces and classes
3. **Persistence**: Batch inserts into PostgreSQL with optimized indexes
4. **Incremental Updates**: File watchers trigger partial re-analysis for changed files

**Performance Characteristics**:
- Initial analysis: 30-120 seconds for large solutions
- Incremental updates: 1-5 seconds per file
- Memory usage: 2-8GB depending on solution size

### Mode 2: Query Flow (Read-Heavy)
This mode serves MCP requests by querying the pre-computed database:

1. **MCP Request**: Client requests symbol information (e.g., findReferences)
2. **Cache Check**: Multi-layer caching (L1: Memory, L2: Redis)
3. **Database Query**: Optimized SQL queries with proper indexes
4. **Response**: Sub-second response times for most operations

**Query Patterns**:
```csharp
// Example: Finding all references to a symbol
var references = await context.SymbolReferences
    .Include(r => r.Symbol)
    .Where(r => r.Symbol.SymbolName == "UserService" && 
               r.Symbol.Kind == SymbolKind.Class)
    .OrderBy(r => r.FilePath)
    .ThenBy(r => r.Line)
    .ToListAsync();
```

### Why This Architecture?

**Traditional Approach (Real-time Analysis)**:
- Every MCP request triggers Roslyn compilation
- 5-30 second response times
- High memory usage per request
- Poor user experience

**Our Approach (Pre-computed + Query)**:
- One-time expensive analysis
- Sub-second query responses
- Predictable memory usage
- Excellent user experience

The architecture explicitly prioritizes query performance over real-time accuracy, with incremental updates maintaining freshness.

## Persistence Strategy

### Overview

The persistence strategy addresses the fundamental performance challenge: Roslyn's semantic analysis is powerful but computationally expensive. Performing real-time analysis for every query would result in unacceptable latency (often 5-30 seconds for large solutions). Our solution implements a multi-layered persistence approach that pre-computes and indexes analysis results.

### Why PostgreSQL + Redis?

The dual-persistence approach serves distinct purposes:

1. **PostgreSQL (Primary Storage)**:
   - Durable storage for pre-computed analysis results
   - Survives application restarts
   - Excellent for complex queries with relationships and joins
   - Advanced indexing capabilities (GIN/GiST for full-text search)
   - Better concurrency handling for read-heavy workloads
   - Superior query optimization for complex symbol analysis
   - Can switch to SQLite later via EF Core abstraction for deployment scenarios

2. **Redis (Hot Cache)**:
   - Sub-millisecond response times for frequently accessed data
   - Distributed cache enables horizontal scaling
   - TTL-based expiration for automatic cleanup
   - Reduces PostgreSQL query load by 80-90%

### Database Schema Design

```csharp
// Domain/Entities/SymbolIndex.cs
namespace Roslyn.Mcp.Domain.Entities;

/// <summary>
/// Represents a indexed symbol (class, method, property, etc.) with its metadata.
/// This is our primary entity for fast symbol lookups.
/// </summary>
public class SymbolIndex
{
    /// <summary>
    /// Composite key: SymbolName + Kind + ProjectId
    /// Example: "UserService_Class_MyProject"
    /// </summary>
    public string Id { get; set; } = string.Empty;
    
    /// <summary>
    /// The symbol name without namespace
    /// Example: "UserService"
    /// </summary>
    public string SymbolName { get; set; } = string.Empty;
    
    /// <summary>
    /// Fully qualified name including namespace
    /// Example: "MyApp.Services.UserService"
    /// </summary>
    public string FullyQualifiedName { get; set; } = string.Empty;
    
    public SymbolKind Kind { get; set; }
    public string ProjectId { get; set; } = string.Empty;
    public string DeclarationFile { get; set; } = string.Empty;
    public int DeclarationLine { get; set; }
    public int DeclarationColumn { get; set; }
    
    /// <summary>
    /// Timestamp for cache invalidation strategies
    /// </summary>
    public DateTime LastIndexed { get; set; }
    
    /// <summary>
    /// File content hash to detect changes
    /// </summary>
    public string FileContentHash { get; set; } = string.Empty;
    
    // Navigation properties for EF Core
    public virtual ICollection<SymbolReference> References { get; set; } = new List<SymbolReference>();
    public virtual ICollection<TypeHierarchy> BaseTypes { get; set; } = new List<TypeHierarchy>();
    public virtual ICollection<TypeHierarchy> DerivedTypes { get; set; } = new List<TypeHierarchy>();
    public virtual ICollection<MethodCallRelation> CalledByMethods { get; set; } = new List<MethodCallRelation>();
    public virtual ICollection<MethodCallRelation> CallsToMethods { get; set; } = new List<MethodCallRelation>();
}

// Domain/Entities/SymbolReference.cs
/// <summary>
/// Represents a location where a symbol is referenced in code
/// </summary>
public class SymbolReference
{
    public int Id { get; set; }
    public string SymbolIndexId { get; set; } = string.Empty;
    public string FilePath { get; set; } = string.Empty;
    public int Line { get; set; }
    public int Column { get; set; }
    public ReferenceKind UsageKind { get; set; }
    
    /// <summary>
    /// Stores the line of code for quick preview without file access
    /// </summary>
    public string CodeSnippet { get; set; } = string.Empty;
    
    /// <summary>
    /// Additional context lines for better understanding
    /// Stored as JSON array
    /// </summary>
    public string ContextJson { get; set; } = string.Empty;
    
    // Navigation property
    public virtual SymbolIndex Symbol { get; set; } = null!;
}

// Domain/Entities/MethodCallRelation.cs
/// <summary>
/// Represents a caller-callee relationship between methods
/// </summary>
public class MethodCallRelation
{
    public int Id { get; set; }
    public string CallerSymbolId { get; set; } = string.Empty;
    public string CalleeSymbolId { get; set; } = string.Empty;
    public string FilePath { get; set; } = string.Empty;
    public int Line { get; set; }
    public int Column { get; set; }
    
    /// <summary>
    /// Indicates if this is a direct call or through interface/virtual dispatch
    /// </summary>
    public bool IsDirectCall { get; set; }
    
    /// <summary>
    /// For async calls, indicates if properly awaited
    /// </summary>
    public bool? IsAwaited { get; set; }
    
    // Navigation properties
    public virtual SymbolIndex CallerSymbol { get; set; } = null!;
    public virtual SymbolIndex CalleeSymbol { get; set; } = null!;
}

// Domain/ValueObjects/SymbolKind.cs
public enum SymbolKind
{
    Class,
    Interface,
    Struct,
    Enum,
    Method,
    Property,
    Field,
    Event,
    Delegate,
    Namespace
}

public enum ReferenceKind
{
    Declaration,
    Read,
    Write,
    Call,
    Implementation,
    Inheritance,
    TypeArgument
}
```

### Entity Framework Configuration

```csharp
// Infrastructure/Persistence/AppDbContext.cs
namespace Roslyn.Mcp.Infrastructure.Persistence;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }
    
    public DbSet<SymbolIndex> Symbols { get; set; }
    public DbSet<SymbolReference> SymbolReferences { get; set; }
    public DbSet<MethodCallRelation> MethodCallRelations { get; set; }
    public DbSet<TypeHierarchy> TypeHierarchies { get; set; }
    public DbSet<IndexingState> IndexingStates { get; set; }
    
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // Configure composite indexes for performance
        modelBuilder.Entity<SymbolIndex>(entity =>
        {
            entity.HasKey(e => e.Id);
            
            // Index for name-based searches
            entity.HasIndex(e => new { e.SymbolName, e.Kind })
                .HasDatabaseName("IX_Symbol_Name_Kind");
            
            // Index for project-scoped queries
            entity.HasIndex(e => new { e.ProjectId, e.Kind })
                .HasDatabaseName("IX_Symbol_Project_Kind");
            
            // Index for file-based queries
            entity.HasIndex(e => e.DeclarationFile)
                .HasDatabaseName("IX_Symbol_File");
        });
        
        modelBuilder.Entity<SymbolReference>(entity =>
        {
            // Composite index for finding all references in a file
            entity.HasIndex(e => new { e.FilePath, e.Line })
                .HasDatabaseName("IX_Reference_File_Line");
            
            // Foreign key relationship
            entity.HasOne(e => e.Symbol)
                .WithMany(s => s.References)
                .HasForeignKey(e => e.SymbolIndexId)
                .OnDelete(DeleteBehavior.Cascade);
        });
        
        modelBuilder.Entity<MethodCallRelation>(entity =>
        {
            entity.HasOne(e => e.CallerSymbol)
                .WithMany(s => s.CallsToMethods)
                .HasForeignKey(e => e.CallerSymbolId)
                .OnDelete(DeleteBehavior.Cascade);
            
            entity.HasOne(e => e.CalleeSymbol)
                .WithMany(s => s.CalledByMethods)
                .HasForeignKey(e => e.CalleeSymbolId)
                .OnDelete(DeleteBehavior.Cascade);
            
            // Index for call graph traversal
            entity.HasIndex(e => e.CallerSymbolId)
                .HasDatabaseName("IX_MethodCall_Caller");
            entity.HasIndex(e => e.CalleeSymbolId)
                .HasDatabaseName("IX_MethodCall_Callee");
        });
    }
}
```

### Indexing Service Implementation

```csharp
// Application/Services/IndexingService.cs
namespace Roslyn.Mcp.Application.Services;

/// <summary>
/// Manages the initial indexing and incremental updates of the symbol database
/// </summary>
public interface IIndexingService
{
    Task<IndexingResult> InitializeIndexAsync(string solutionPath, CancellationToken ct = default);
    Task<IndexingResult> RefreshIndexAsync(IEnumerable<string> changedFiles, CancellationToken ct = default);
    Task<bool> IsIndexCurrentAsync(string projectId);
    Task<IndexingStatistics> GetIndexingStatisticsAsync();
}

public class RoslynIndexingService : IIndexingService
{
    private readonly IDbContextFactory<AppDbContext> _dbContextFactory;
    private readonly IWorkspaceService _workspaceService;
    private readonly ISemanticAnalysisService _semanticAnalysis;
    private readonly IDistributedCache _cache;
    private readonly ILogger<RoslynIndexingService> _logger;
    
    public async Task<IndexingResult> InitializeIndexAsync(string solutionPath, CancellationToken ct = default)
    {
        _logger.LogInformation("Starting initial index for solution: {SolutionPath}", solutionPath);
        
        var solution = await _workspaceService.LoadSolutionAsync(solutionPath);
        var result = new IndexingResult { SolutionPath = solutionPath };
        
        // Process projects in parallel for better performance
        var projectTasks = solution.Projects.Select(project => 
            IndexProjectAsync(project, result, ct)
        );
        
        await Task.WhenAll(projectTasks);
        
        // Update indexing state
        await using var context = await _dbContextFactory.CreateDbContextAsync(ct);
        var state = new IndexingState
        {
            SolutionPath = solutionPath,
            LastFullIndex = DateTime.UtcNow,
            TotalSymbolsIndexed = result.TotalSymbolsIndexed,
            Status = IndexingStatus.Completed
        };
        
        context.IndexingStates.Add(state);
        await context.SaveChangesAsync(ct);
        
        _logger.LogInformation("Indexing completed. Indexed {SymbolCount} symbols in {Duration}ms",
            result.TotalSymbolsIndexed, result.Duration.TotalMilliseconds);
            
        return result;
    }
    
    private async Task IndexProjectAsync(Project project, IndexingResult result, CancellationToken ct)
    {
        var compilation = await project.GetCompilationAsync(ct);
        if (compilation == null) return;
        
        var symbols = new List<SymbolIndex>();
        var references = new List<SymbolReference>();
        
        // Visit all syntax trees in the project
        foreach (var tree in compilation.SyntaxTrees)
        {
            var semanticModel = compilation.GetSemanticModel(tree);
            var root = await tree.GetRootAsync(ct);
            
            // Use a custom CSharpSyntaxWalker to visit all nodes
            var walker = new SymbolIndexingWalker(semanticModel, project.Id.ToString());
            walker.Visit(root);
            
            symbols.AddRange(walker.DiscoveredSymbols);
            references.AddRange(walker.DiscoveredReferences);
        }
        
        // Batch insert for performance
        await BatchInsertSymbolsAsync(symbols, references, ct);
        
        // Invalidate relevant cache entries
        await InvalidateCacheForProjectAsync(project.Id.ToString());
        
        Interlocked.Add(ref result.TotalSymbolsIndexed, symbols.Count);
    }
    
    private async Task BatchInsertSymbolsAsync(
        List<SymbolIndex> symbols, 
        List<SymbolReference> references,
        CancellationToken ct)
    {
        const int batchSize = 1000;
        
        await using var context = await _dbContextFactory.CreateDbContextAsync(ct);
        
        // Use EF Core's bulk operations for better performance
        for (int i = 0; i < symbols.Count; i += batchSize)
        {
            var batch = symbols.Skip(i).Take(batchSize);
            context.Symbols.AddRange(batch);
            
            if (i % (batchSize * 10) == 0)
            {
                // Periodically save to avoid memory issues
                await context.SaveChangesAsync(ct);
                context.ChangeTracker.Clear();
            }
        }
        
        await context.SaveChangesAsync(ct);
    }
}
```

---

## Clean Architecture

### Overview

The architecture follows Domain-Driven Design (DDD) principles with clear separation of concerns. This approach ensures the core business logic remains independent of infrastructure concerns, making the system more maintainable, testable, and adaptable to change.

### Project Structure

```
Roslyn.Mcp.Server/
├── SharedKernel/             # Shared foundational types
│   ├── Entity.cs
│   ├── Error.cs
│   ├── ErrorType.cs
│   ├── ICommand.cs
│   ├── ICommandHandler.cs
│   ├── IDateTimeProvider.cs
│   ├── IDomainEvent.cs
│   ├── IDomainEventHandler.cs
│   ├── IQuery.cs
│   ├── IQueryHandler.cs
│   ├── Result.cs
│   └── ValidationError.cs
├── Domain/                   # Core business logic and entities
│   ├── Entities/            # Domain entities (POCOs)
│   ├── Events/              # Domain events
│   ├── Interfaces/          # Domain service interfaces
│   └── ValueObjects/        # Immutable value objects
├── Infrastructure/          # External concerns and implementations
│   ├── Roslyn/             # Roslyn-specific implementations
│   │   ├── SyntaxAnalysisService.cs
│   │   ├── SemanticAnalysisService.cs
│   │   └── WorkspaceService.cs
│   ├── Persistence/        # Data access layer
│   │   ├── AppDbContext.cs
│   │   ├── Repositories/
│   │   └── Migrations/
│   ├── Caching/            # Caching implementations
│   │   ├── DistributedCacheService.cs
│   │   └── CacheKeyGenerator.cs
│   ├── Dispatchers/        # CQRS dispatchers
│   │   ├── CommandDispatcher.cs
│   │   ├── QueryDispatcher.cs
│   │   └── DomainEventDispatcher.cs
│   └── Services/           # Infrastructure services
│       └── SystemDateTimeProvider.cs
├── Application/             # Application business logic
│   ├── Abstractions/       # Application interfaces
│   │   ├── ICommandDispatcher.cs
│   │   └── IQueryDispatcher.cs
│   ├── Commands/           # Command handlers
│   ├── Queries/            # Query handlers
│   ├── EventHandlers/      # Domain event handlers
│   ├── Services/           # Application services
│   └── DTOs/               # Data transfer objects
└── McpServer/               # Presentation layer (MCP endpoints)
    ├── Handlers/           # MCP request handlers
    ├── Middleware/         # Cross-cutting concerns
    └── Program.cs          # Application entry point
```

### Layer Responsibilities

#### Domain Layer
The innermost layer containing enterprise business rules:
- **Entities**: Core business objects with identity
- **Value Objects**: Immutable objects without identity
- **Domain Services**: Business logic that doesn't fit in entities
- **Interfaces**: Contracts for infrastructure services

#### Infrastructure Layer
Technical implementations and external concerns:
- **Roslyn Integration**: Wraps Roslyn APIs with domain-friendly interfaces
- **Persistence**: EF Core implementations and repositories
- **Caching**: Redis and in-memory caching strategies
- **External Services**: Any third-party integrations

#### Application Layer
Application-specific business rules:
- **Use Cases**: Orchestrates domain and infrastructure
- **DTOs**: Shapes data for external consumption
- **Mappers**: Converts between domain entities and DTOs
- **Validators**: Input validation logic

#### McpServer Layer (Presentation)
MCP protocol handling and API concerns:
- **Handlers**: Process MCP requests and responses
- **Middleware**: Logging, error handling, authentication
- **Dependency Injection**: Wires up the application

### Service Interfaces and Implementations

```csharp
// Domain/Interfaces/IWorkspaceService.cs
namespace Roslyn.Mcp.Domain.Interfaces;

/// <summary>
/// Abstraction over Roslyn workspace operations.
/// This interface belongs to the domain but is implemented in Infrastructure.
/// </summary>
public interface IWorkspaceService
{
    /// <summary>
    /// Loads a solution from disk into memory
    /// </summary>
    Task<Solution> LoadSolutionAsync(string solutionPath, CancellationToken ct = default);
    
    /// <summary>
    /// Gets a specific project by ID
    /// </summary>
    Task<Project?> GetProjectAsync(ProjectId projectId, CancellationToken ct = default);
    
    /// <summary>
    /// Streams all documents in a project for processing
    /// </summary>
    IAsyncEnumerable<Document> GetDocumentsAsync(ProjectId projectId, CancellationToken ct = default);
    
    /// <summary>
    /// Registers a callback for file system changes
    /// </summary>
    void RegisterFileWatcher(Action<FileChangeEventArgs> callback);
    
    /// <summary>
    /// Gets current workspace diagnostic options
    /// </summary>
    WorkspaceDiagnosticOptions GetDiagnosticOptions();
}

// Infrastructure/Roslyn/WorkspaceService.cs
namespace Roslyn.Mcp.Infrastructure.Roslyn;

/// <summary>
/// Concrete implementation using MSBuildWorkspace
/// </summary>
public class WorkspaceService : IWorkspaceService, IDisposable
{
    private readonly ILogger<WorkspaceService> _logger;
    private readonly Dictionary<string, MSBuildWorkspace> _workspaces = new();
    private readonly FileSystemWatcher _fileWatcher;
    private readonly SemaphoreSlim _workspaceLock = new(1, 1);
    
    public WorkspaceService(ILogger<WorkspaceService> logger, IOptions<WorkspaceOptions> options)
    {
        _logger = logger;
        
        // Configure MSBuild to find the .NET SDK
        MSBuildLocator.RegisterDefaults();
        
        // Setup file watcher for incremental updates
        _fileWatcher = new FileSystemWatcher
        {
            NotifyFilter = NotifyFilters.LastWrite | NotifyFilters.FileName,
            Filter = "*.cs",
            IncludeSubdirectories = true
        };
    }
    
    public async Task<Solution> LoadSolutionAsync(string solutionPath, CancellationToken ct = default)
    {
        await _workspaceLock.WaitAsync(ct);
        try
        {
            // Check if already loaded
            if (_workspaces.TryGetValue(solutionPath, out var existingWorkspace))
            {
                return existingWorkspace.CurrentSolution;
            }
            
            _logger.LogInformation("Loading solution from {Path}", solutionPath);
            
            var workspace = MSBuildWorkspace.Create();
            
            // Register diagnostic handler for build issues
            workspace.WorkspaceFailed += (sender, args) =>
            {
                _logger.LogWarning("Workspace diagnostic: {Message}", args.Diagnostic.Message);
            };
            
            var solution = await workspace.OpenSolutionAsync(solutionPath, cancellationToken: ct);
            
            _workspaces[solutionPath] = workspace;
            
            // Start watching for changes
            _fileWatcher.Path = Path.GetDirectoryName(solutionPath)!;
            _fileWatcher.EnableRaisingEvents = true;
            
            return solution;
        }
        finally
        {
            _workspaceLock.Release();
        }
    }
    
    public async IAsyncEnumerable<Document> GetDocumentsAsync(
        ProjectId projectId, 
        [EnumeratorCancellation] CancellationToken ct = default)
    {
        var project = await GetProjectAsync(projectId, ct);
        if (project == null) yield break;
        
        foreach (var document in project.Documents)
        {
            // Skip generated files
            if (document.FilePath?.Contains(".g.cs") == true) continue;
            
            yield return document;
        }
    }
}

// Domain/Interfaces/ISemanticAnalysisService.cs
namespace Roslyn.Mcp.Domain.Interfaces;

/// <summary>
/// High-level semantic analysis operations.
/// These are expensive operations that benefit from caching.
/// </summary>
public interface ISemanticAnalysisService
{
    /// <summary>
    /// Finds all symbols matching the given criteria
    /// </summary>
    Task<IEnumerable<ISymbol>> FindSymbolsAsync(
        Solution solution, 
        string name, 
        SymbolKind? kind = null,
        CancellationToken ct = default);
    
    /// <summary>
    /// Finds all references to a symbol across the solution
    /// </summary>
    Task<IEnumerable<ReferenceLocation>> FindReferencesAsync(
        ISymbol symbol,
        Solution solution,
        CancellationToken ct = default);
    
    /// <summary>
    /// Gets the complete type hierarchy for a type symbol
    /// </summary>
    Task<TypeHierarchyInfo> GetTypeHierarchyAsync(
        INamedTypeSymbol typeSymbol,
        Solution solution,
        CancellationToken ct = default);
    
    /// <summary>
    /// Performs data flow analysis on a method
    /// </summary>
    Task<DataFlowAnalysis?> AnalyzeDataFlowAsync(
        IMethodSymbol method,
        CancellationToken ct = default);
}

// Application/Services/QueryService.cs
namespace Roslyn.Mcp.Application.Services;

/// <summary>
/// Orchestrates queries by combining cached data with real-time analysis
/// </summary>
public interface IQueryService
{
    Task<FindReferencesResult> FindReferencesAsync(FindReferencesQuery query, CancellationToken ct = default);
    Task<TypeHierarchyResult> GetTypeHierarchyAsync(TypeHierarchyQuery query, CancellationToken ct = default);
    Task<CallGraphResult> GetCallGraphAsync(CallGraphQuery query, CancellationToken ct = default);
}

public class QueryService : IQueryService
{
    private readonly ISymbolRepository _symbolRepo;
    private readonly ISemanticAnalysisService _semanticAnalysis;
    private readonly IDistributedCache _cache;
    private readonly ILogger<QueryService> _logger;
    
    public async Task<FindReferencesResult> FindReferencesAsync(FindReferencesQuery query, CancellationToken ct = default)
    {
        // Generate a cache key based on query parameters
        var cacheKey = CacheKeyGenerator.ForFindReferences(query);
        
        // Try cache first (Redis)
        var cached = await _cache.GetAsync<FindReferencesResult>(cacheKey, ct);
        if (cached != null)
        {
            _logger.LogDebug("Cache hit for FindReferences: {SymbolName}", query.SymbolName);
            return cached;
        }
        
        // Try persisted index (SQLite)
        var symbolId = GenerateSymbolId(query);
        var indexedData = await _symbolRepo.GetSymbolWithReferencesAsync(symbolId, ct);
        
        if (indexedData != null && await IsIndexCurrentAsync(indexedData))
        {
            var result = MapToResult(indexedData);
            
            // Populate cache for next time
            await _cache.SetAsync(cacheKey, result, new DistributedCacheEntryOptions
            {
                SlidingExpiration = TimeSpan.FromMinutes(15),
                AbsoluteExpirationRelativeToNow = TimeSpan.FromHours(1)
            }, ct);
            
            return result;
        }
        
        // Fall back to real-time analysis
        _logger.LogInformation("Performing real-time analysis for {SymbolName}", query.SymbolName);
        return await PerformRealtimeAnalysisAsync(query, ct);
    }
    
    private async Task<bool> IsIndexCurrentAsync(SymbolIndex symbol)
    {
        // Check if the file has been modified since indexing
        var fileInfo = new FileInfo(symbol.DeclarationFile);
        return fileInfo.LastWriteTimeUtc <= symbol.LastIndexed;
    }
}
```

### Repository Pattern Implementation

```csharp
// Domain/Interfaces/ISymbolRepository.cs
namespace Roslyn.Mcp.Domain.Interfaces;

/// <summary>
/// Repository interface for symbol persistence.
/// Note: This is a domain interface but will be implemented in Infrastructure.
/// </summary>
public interface ISymbolRepository
{
    Task<SymbolIndex?> GetSymbolAsync(string symbolId, CancellationToken ct = default);
    Task<SymbolIndex?> GetSymbolWithReferencesAsync(string symbolId, CancellationToken ct = default);
    Task<IEnumerable<SymbolReference>> GetReferencesAsync(string symbolId, int skip = 0, int take = 100, CancellationToken ct = default);
    Task<int> GetReferenceCountAsync(string symbolId, CancellationToken ct = default);
    Task BatchInsertSymbolsAsync(IEnumerable<SymbolIndex> symbols, CancellationToken ct = default);
    Task UpdateSymbolAsync(SymbolIndex symbol, CancellationToken ct = default);
}

// Infrastructure/Persistence/Repositories/SymbolRepository.cs
namespace Roslyn.Mcp.Infrastructure.Persistence.Repositories;

/// <summary>
/// EF Core implementation of the symbol repository
/// </summary>
public class SymbolRepository : ISymbolRepository
{
    private readonly IDbContextFactory<AppDbContext> _contextFactory;
    private readonly ILogger<SymbolRepository> _logger;
    
    public SymbolRepository(IDbContextFactory<AppDbContext> contextFactory, ILogger<SymbolRepository> logger)
    {
        _contextFactory = contextFactory;
        _logger = logger;
    }
    
    public async Task<SymbolIndex?> GetSymbolWithReferencesAsync(string symbolId, CancellationToken ct = default)
    {
        await using var context = await _contextFactory.CreateDbContextAsync(ct);
        
        // Use Include for eager loading of related data
        return await context.Symbols
            .Include(s => s.References)
            .Include(s => s.BaseTypes)
            .Include(s => s.DerivedTypes)
            .AsSplitQuery() // Optimize for multiple includes
            .AsNoTrackingWithIdentityResolution() // Read-only query optimization
            .FirstOrDefaultAsync(s => s.Id == symbolId, ct);
    }
    
    public async Task<IEnumerable<SymbolReference>> GetReferencesAsync(
        string symbolId, 
        int skip = 0, 
        int take = 100, 
        CancellationToken ct = default)
    {
        await using var context = await _contextFactory.CreateDbContextAsync(ct);
        
        return await context.SymbolReferences
            .Where(r => r.SymbolIndexId == symbolId)
            .OrderBy(r => r.FilePath)
            .ThenBy(r => r.Line)
            .Skip(skip)
            .Take(take)
            .AsNoTracking()
            .ToListAsync(ct);
    }
    
    public async Task BatchInsertSymbolsAsync(IEnumerable<SymbolIndex> symbols, CancellationToken ct = default)
    {
        await using var context = await _contextFactory.CreateDbContextAsync(ct);
        
        // Use a transaction for consistency
        await using var transaction = await context.Database.BeginTransactionAsync(ct);
        
        try
        {
            // Disable change tracking for bulk operations
            context.ChangeTracker.AutoDetectChangesEnabled = false;
            
            const int batchSize = 1000;
            var symbolList = symbols.ToList();
            
            for (int i = 0; i < symbolList.Count; i += batchSize)
            {
                var batch = symbolList.Skip(i).Take(batchSize);
                context.Symbols.AddRange(batch);
                
                // Save periodically to avoid memory issues
                if ((i + batchSize) % 5000 == 0)
                {
                    await context.SaveChangesAsync(ct);
                    context.ChangeTracker.Clear();
                    _logger.LogDebug("Inserted {Count} symbols", i + batchSize);
                }
            }
            
            await context.SaveChangesAsync(ct);
            await transaction.CommitAsync(ct);
            
            _logger.LogInformation("Successfully inserted {Count} symbols", symbolList.Count);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to batch insert symbols");
            await transaction.RollbackAsync(ct);
            throw;
        }
        finally
        {
            context.ChangeTracker.AutoDetectChangesEnabled = true;
        }
    }
}
```

### Custom CQRS Implementation

Given MediatR's move to commercial licensing, we implement a lightweight CQRS pattern following best practices. This approach gives us full control and avoids external dependencies.

```csharp
// SharedKernel/ICommand.cs
namespace Roslyn.Mcp.SharedKernel;

/// <summary>
/// Marker interface for commands
/// </summary>
public interface ICommand
{
}

/// <summary>
/// Marker interface for commands that return a result
/// </summary>
public interface ICommand<TResponse> : ICommand
{
}

// SharedKernel/IQuery.cs
namespace Roslyn.Mcp.SharedKernel;

/// <summary>
/// Marker interface for queries - queries should always return data
/// </summary>
public interface IQuery<TResponse>
{
}

// SharedKernel/ICommandHandler.cs
namespace Roslyn.Mcp.SharedKernel;

/// <summary>
/// Defines a handler for a command
/// </summary>
public interface ICommandHandler<in TCommand> where TCommand : ICommand
{
    Task<Result> Handle(TCommand command, CancellationToken cancellationToken = default);
}

/// <summary>
/// Defines a handler for a command that returns a response
/// </summary>
public interface ICommandHandler<in TCommand, TResponse> where TCommand : ICommand<TResponse>
{
    Task<Result<TResponse>> Handle(TCommand command, CancellationToken cancellationToken = default);
}

// SharedKernel/IQueryHandler.cs
namespace Roslyn.Mcp.SharedKernel;

/// <summary>
/// Defines a handler for a query
/// </summary>
public interface IQueryHandler<in TQuery, TResponse> where TQuery : IQuery<TResponse>
{
    Task<Result<TResponse>> Handle(TQuery query, CancellationToken cancellationToken = default);
}

// Application/Abstractions/ICommandDispatcher.cs
namespace Roslyn.Mcp.Application.Abstractions;

/// <summary>
/// Dispatches commands to their handlers
/// </summary>
public interface ICommandDispatcher
{
    Task<Result> Dispatch<TCommand>(TCommand command, CancellationToken cancellationToken = default) 
        where TCommand : ICommand;
        
    Task<Result<TResponse>> Dispatch<TCommand, TResponse>(TCommand command, CancellationToken cancellationToken = default) 
        where TCommand : ICommand<TResponse>;
}

// Application/Abstractions/IQueryDispatcher.cs
namespace Roslyn.Mcp.Application.Abstractions;

/// <summary>
/// Dispatches queries to their handlers
/// </summary>
public interface IQueryDispatcher
{
    Task<Result<TResponse>> Dispatch<TQuery, TResponse>(TQuery query, CancellationToken cancellationToken = default) 
        where TQuery : IQuery<TResponse>;
}

// Infrastructure/Dispatchers/CommandDispatcher.cs
namespace Roslyn.Mcp.Infrastructure.Dispatchers;

public class CommandDispatcher : ICommandDispatcher
{
    private readonly IServiceProvider _serviceProvider;
    
    public CommandDispatcher(IServiceProvider serviceProvider)
    {
        _serviceProvider = serviceProvider;
    }
    
    public async Task<Result> Dispatch<TCommand>(TCommand command, CancellationToken cancellationToken = default) 
        where TCommand : ICommand
    {
        var handler = _serviceProvider.GetRequiredService<ICommandHandler<TCommand>>();
        return await handler.Handle(command, cancellationToken);
    }
    
    public async Task<Result<TResponse>> Dispatch<TCommand, TResponse>(TCommand command, CancellationToken cancellationToken = default) 
        where TCommand : ICommand<TResponse>
    {
        var handler = _serviceProvider.GetRequiredService<ICommandHandler<TCommand, TResponse>>();
        return await handler.Handle(command, cancellationToken);
    }
}

// Infrastructure/Dispatchers/QueryDispatcher.cs
namespace Roslyn.Mcp.Infrastructure.Dispatchers;

public class QueryDispatcher : IQueryDispatcher
{
    private readonly IServiceProvider _serviceProvider;
    
    public QueryDispatcher(IServiceProvider serviceProvider)
    {
        _serviceProvider = serviceProvider;
    }
    
    public async Task<Result<TResponse>> Dispatch<TQuery, TResponse>(TQuery query, CancellationToken cancellationToken = default) 
        where TQuery : IQuery<TResponse>
    {
        var handler = _serviceProvider.GetRequiredService<IQueryHandler<TQuery, TResponse>>();
        return await handler.Handle(query, cancellationToken);
    }
}
```

### Integrating SharedKernel Types

The SharedKernel provides foundational types that enforce consistency across the application:

```csharp
// Example: Query implementation using Result pattern
// Application/Queries/FindReferences/FindReferencesQuery.cs
namespace Roslyn.Mcp.Application.Queries.FindReferences;

public sealed record FindReferencesQuery(
    string SymbolName,
    SymbolKind? SymbolKind,
    string? ProjectScope) : IQuery<FindReferencesResponse>;

public sealed record FindReferencesResponse(
    IReadOnlyList<SymbolReferenceDto> References,
    int TotalCount);

// Application/Queries/FindReferences/FindReferencesQueryHandler.cs
public sealed class FindReferencesQueryHandler : IQueryHandler<FindReferencesQuery, FindReferencesResponse>
{
    private readonly ISymbolRepository _symbolRepository;
    private readonly ILogger<FindReferencesQueryHandler> _logger;
    
    public FindReferencesQueryHandler(
        ISymbolRepository symbolRepository,
        ILogger<FindReferencesQueryHandler> logger)
    {
        _symbolRepository = symbolRepository;
        _logger = logger;
    }
    
    public async Task<Result<FindReferencesResponse>> Handle(
        FindReferencesQuery query, 
        CancellationToken cancellationToken = default)
    {
        // Validate input
        if (string.IsNullOrWhiteSpace(query.SymbolName))
        {
            return Result.Failure<FindReferencesResponse>(
                Error.Validation("FindReferences.SymbolNameRequired", "Symbol name is required"));
        }
        
        try
        {
            var symbolId = GenerateSymbolId(query);
            var symbol = await _symbolRepository.GetSymbolWithReferencesAsync(symbolId, cancellationToken);
            
            if (symbol is null)
            {
                return Result.Failure<FindReferencesResponse>(
                    Error.NotFound("FindReferences.SymbolNotFound", $"Symbol '{query.SymbolName}' not found"));
            }
            
            var references = symbol.References
                .Select(r => new SymbolReferenceDto(
                    r.FilePath,
                    r.Line,
                    r.Column,
                    r.CodeSnippet,
                    r.UsageKind.ToString()))
                .ToList();
            
            return Result.Success(new FindReferencesResponse(references, references.Count));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error finding references for symbol {SymbolName}", query.SymbolName);
            return Result.Failure<FindReferencesResponse>(
                Error.Failure("FindReferences.Error", "An error occurred while finding references"));
        }
    }
    
    private static string GenerateSymbolId(FindReferencesQuery query) =>
        $"{query.SymbolName}_{query.SymbolKind?.ToString() ?? "All"}_{query.ProjectScope ?? "Solution"}";
}

// Example: Command with domain events
// Application/Commands/RefreshIndex/RefreshIndexCommand.cs
namespace Roslyn.Mcp.Application.Commands.RefreshIndex;

public sealed record RefreshIndexCommand(
    string ProjectId,
    IReadOnlyList<string> ChangedFiles) : ICommand;

// Application/Commands/RefreshIndex/RefreshIndexCommandHandler.cs
public sealed class RefreshIndexCommandHandler : ICommandHandler<RefreshIndexCommand>
{
    private readonly IIndexingService _indexingService;
    private readonly IDateTimeProvider _dateTimeProvider;
    private readonly IDomainEventDispatcher _domainEventDispatcher;
    
    public async Task<Result> Handle(RefreshIndexCommand command, CancellationToken cancellationToken = default)
    {
        // Validate
        var validationErrors = new List<Error>();
        
        if (string.IsNullOrWhiteSpace(command.ProjectId))
        {
            validationErrors.Add(Error.Validation("RefreshIndex.ProjectIdRequired", "Project ID is required"));
        }
        
        if (command.ChangedFiles.Count == 0)
        {
            validationErrors.Add(Error.Validation("RefreshIndex.NoFiles", "No files to refresh"));
        }
        
        if (validationErrors.Any())
        {
            return Result.Failure(new ValidationError(validationErrors.ToArray()));
        }
        
        // Execute
        var result = await _indexingService.RefreshIndexAsync(command.ChangedFiles, cancellationToken);
        
        if (!result.Success)
        {
            return Result.Failure(Error.Failure("RefreshIndex.Failed", result.ErrorMessage));
        }
        
        // Raise domain event
        var @event = new IndexRefreshedEvent(
            command.ProjectId,
            command.ChangedFiles.Count,
            _dateTimeProvider.UtcNow);
            
        await _domainEventDispatcher.Dispatch(@event, cancellationToken);
        
        return Result.Success();
    }
}

// Domain/Events/IndexRefreshedEvent.cs
namespace Roslyn.Mcp.Domain.Events;

public sealed record IndexRefreshedEvent(
    string ProjectId,
    int FileCount,
    DateTime OccurredAt) : IDomainEvent;

// Application/EventHandlers/IndexRefreshedEventHandler.cs
namespace Roslyn.Mcp.Application.EventHandlers;

public sealed class IndexRefreshedEventHandler : IDomainEventHandler<IndexRefreshedEvent>
{
    private readonly IDistributedCache _cache;
    private readonly ILogger<IndexRefreshedEventHandler> _logger;
    
    public async Task Handle(IndexRefreshedEvent domainEvent, CancellationToken cancellationToken)
    {
        _logger.LogInformation(
            "Index refreshed for project {ProjectId} with {FileCount} files", 
            domainEvent.ProjectId, 
            domainEvent.FileCount);
        
        // Invalidate relevant caches
        var cachePattern = $"*{domainEvent.ProjectId}*";
        await _cache.RemoveByPatternAsync(cachePattern, cancellationToken);
    }
}
```

### Error Handling in MCP Endpoints

The Result pattern integrates seamlessly with MCP endpoints:

```csharp
// Server/Handlers/McpHandlerBase.cs
namespace Roslyn.Mcp.Server.Handlers;

public abstract class McpHandlerBase
{
    protected static McpResponse<T> ToMcpResponse<T>(Result<T> result)
    {
        if (result.IsSuccess)
        {
            return McpResponse<T>.Success(result.Value);
        }
        
        var errorResponse = result.Error.Type switch
        {
            ErrorType.NotFound => McpResponse<T>.NotFound(result.Error.Code, result.Error.Description),
            ErrorType.Validation => McpResponse<T>.BadRequest(result.Error.Code, result.Error.Description),
            ErrorType.Conflict => McpResponse<T>.Conflict(result.Error.Code, result.Error.Description),
            _ => McpResponse<T>.ServerError(result.Error.Code, result.Error.Description)
        };
        
        return errorResponse;
    }
}

// Server/Handlers/FindReferencesHandler.cs
namespace Roslyn.Mcp.Server.Handlers;

[McpHandler("findReferences")]
public sealed class FindReferencesHandler : McpHandlerBase, IMcpHandler<FindReferencesRequest, FindReferencesResponse>
{
    private readonly IQueryDispatcher _queryDispatcher;
    
    public FindReferencesHandler(IQueryDispatcher queryDispatcher)
    {
        _queryDispatcher = queryDispatcher;
    }
    
    public async Task<McpResponse<FindReferencesResponse>> Handle(
        FindReferencesRequest request, 
        CancellationToken cancellationToken)
    {
        var query = new FindReferencesQuery(
            request.SymbolName,
            request.SymbolKind,
            request.ProjectScope);
            
        var result = await _queryDispatcher.Dispatch<FindReferencesQuery, FindReferencesResponse>(
            query, 
            cancellationToken);
        
        return ToMcpResponse(result);
    }
}
```

---

## Performance Optimization

### Multi-Layer Caching Strategy

The caching strategy is designed to minimize latency while maintaining data consistency:

```csharp
// Infrastructure/Caching/CachedQueryService.cs
namespace Roslyn.Mcp.Infrastructure.Caching;

/// <summary>
/// Decorator that adds caching to the query service
/// </summary>
public class CachedQueryService : IQueryService
{
    private readonly IQueryService _innerService;
    private readonly IMemoryCache _l1Cache; // In-process cache
    private readonly IDistributedCache _l2Cache; // Redis cache
    private readonly ILogger<CachedQueryService> _logger;
    
    // Cache configuration
    private readonly MemoryCacheEntryOptions _l1Options = new()
    {
        SlidingExpiration = TimeSpan.FromMinutes(5),
        Size = 1 // Assuming cache size limits are configured
    };
    
    private readonly DistributedCacheEntryOptions _l2Options = new()
    {
        SlidingExpiration = TimeSpan.FromMinutes(30),
        AbsoluteExpirationRelativeToNow = TimeSpan.FromHours(2)
    };
    
    public async Task<FindReferencesResult> FindReferencesAsync(FindReferencesQuery query, CancellationToken ct = default)
    {
        var cacheKey = CacheKeyGenerator.ForFindReferences(query);
        
        // L1 Cache (Memory) - Fastest
        if (_l1Cache.TryGetValue<FindReferencesResult>(cacheKey, out var l1Result))
        {
            _logger.LogDebug("L1 cache hit for {CacheKey}", cacheKey);
            return l1Result!;
        }
        
        // L2 Cache (Redis) - Fast
        var l2Result = await _l2Cache.GetAsync<FindReferencesResult>(cacheKey, ct);
        if (l2Result != null)
        {
            _logger.LogDebug("L2 cache hit for {CacheKey}", cacheKey);
            
            // Populate L1 for next time
            _l1Cache.Set(cacheKey, l2Result, _l1Options);
            return l2Result;
        }
        
        // Cache miss - execute query
        _logger.LogDebug("Cache miss for {CacheKey}, executing query", cacheKey);
        var result = await _innerService.FindReferencesAsync(query, ct);
        
        // Populate both cache layers
        await Task.WhenAll(
            Task.Run(() => _l1Cache.Set(cacheKey, result, _l1Options)),
            _l2Cache.SetAsync(cacheKey, result, _l2Options, ct)
        );
        
        return result;
    }
}

// Infrastructure/Caching/CacheKeyGenerator.cs
public static class CacheKeyGenerator
{
    /// <summary>
    /// Generates consistent cache keys for queries
    /// </summary>
    public static string ForFindReferences(FindReferencesQuery query)
    {
        // Include all parameters that affect the result
        var keyParts = new[]
        {
            "find_refs",
            query.SymbolName.ToLowerInvariant(),
            query.SymbolKind?.ToString() ?? "all",
            query.ProjectScope ?? "solution"
        };
        
        return string.Join(":", keyParts);
    }
    
    public static string ForTypeHierarchy(TypeHierarchyQuery query)
    {
        return $"type_hierarchy:{query.TypeName.ToLowerInvariant()}:{query.Direction}:{query.IncludeInterfaces}";
    }
}
```

### Incremental Updates

To maintain index freshness without full re-indexing:

```csharp
// Application/Services/IncrementalIndexingService.cs
namespace Roslyn.Mcp.Application.Services;

/// <summary>
/// Handles incremental updates to the symbol index as files change
/// </summary>
public class IncrementalIndexingService : BackgroundService
{
    private readonly IServiceProvider _serviceProvider;
    private readonly ILogger<IncrementalIndexingService> _logger;
    private readonly Channel<FileChangeEvent> _changeQueue;
    private readonly TimeSpan _debounceInterval = TimeSpan.FromMilliseconds(500);
    
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        // Process changes in batches for efficiency
        var batch = new Dictionary<string, FileChangeEvent>();
        var lastProcessTime = DateTime.UtcNow;
        
        await foreach (var change in _changeQueue.Reader.ReadAllAsync(stoppingToken))
        {
            // Debounce rapid changes to the same file
            batch[change.FilePath] = change;
            
            // Process batch when:
            // 1. We have enough changes
            // 2. Enough time has passed
            // 3. No more changes pending
            var shouldProcess = batch.Count >= 10 ||
                               DateTime.UtcNow - lastProcessTime > _debounceInterval ||
                               !_changeQueue.Reader.TryPeek(out _);
            
            if (shouldProcess && batch.Any())
            {
                await ProcessBatchAsync(batch.Values.ToList(), stoppingToken);
                batch.Clear();
                lastProcessTime = DateTime.UtcNow;
            }
        }
    }
    
    private async Task ProcessBatchAsync(List<FileChangeEvent> changes, CancellationToken ct)
    {
        using var scope = _serviceProvider.CreateScope();
        var indexingService = scope.ServiceProvider.GetRequiredService<IIndexingService>();
        
        try
        {
            _logger.LogInformation("Processing {Count} file changes", changes.Count);
            
            // Group changes by project for efficient processing
            var changesByProject = changes.GroupBy(c => GetProjectFromPath(c.FilePath));
            
            foreach (var projectGroup in changesByProject)
            {
                var projectId = projectGroup.Key;
                var projectChanges = projectGroup.ToList();
                
                // Determine if we need partial or full project re-index
                if (projectChanges.Count > 50) // Threshold for full re-index
                {
                    await indexingService.ReindexProjectAsync(projectId, ct);
                }
                else
                {
                    await indexingService.RefreshIndexAsync(projectChanges.Select(c => c.FilePath), ct);
                }
                
                // Invalidate caches for affected symbols
                await InvalidateCachesForFilesAsync(projectChanges.Select(c => c.FilePath), ct);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to process file changes");
        }
    }
}
```

### Query Optimization

For complex queries like call graphs, we use graph algorithms and batch loading:

```csharp
// Application/Services/CallGraphService.cs
namespace Roslyn.Mcp.Application.Services;

public class CallGraphService : ICallGraphService
{
    private readonly ISymbolRepository _symbolRepo;
    private readonly IMemoryCache _cache;
    
    public async Task<CallGraphResult> GetCallGraphAsync(CallGraphQuery query, CancellationToken ct = default)
    {
        var visitedMethods = new HashSet<string>();
        var result = new CallGraphResult
        {
            Method = await GetMethodInfoAsync(query.ClassName, query.MethodName, ct)
        };
        
        // Use a breadth-first search with level tracking
        var queue = new Queue<(string methodId, int depth)>();
        queue.Enqueue((result.Method.Id, 0));
        
        while (queue.Count > 0 && !ct.IsCancellationRequested)
        {
            var (currentMethodId, depth) = queue.Dequeue();
            
            if (depth >= query.MaxDepth || !visitedMethods.Add(currentMethodId))
                continue;
            
            // Batch load relationships for efficiency
            var relations = await GetMethodRelationsAsync(currentMethodId, query.Direction, ct);
            
            foreach (var relation in relations)
            {
                if (query.Direction == CallGraphDirection.Callers || query.Direction == CallGraphDirection.Both)
                {
                    result.Callers.Add(MapToCallerInfo(relation));
                    
                    if (depth + 1 < query.MaxDepth)
                        queue.Enqueue((relation.CallerId, depth + 1));
                }
                
                if (query.Direction == CallGraphDirection.Callees || query.Direction == CallGraphDirection.Both)
                {
                    result.Callees.Add(MapToCalleeInfo(relation));
                    
                    if (depth + 1 < query.MaxDepth)
                        queue.Enqueue((relation.CalleeId, depth + 1));
                }
            }
        }
        
        return result;
    }
    
    private async Task<IEnumerable<MethodCallRelation>> GetMethodRelationsAsync(
        string methodId, 
        CallGraphDirection direction, 
        CancellationToken ct)
    {
        // Cache method relations since they're expensive to compute
        var cacheKey = $"method_relations:{methodId}:{direction}";
        
        if (_cache.TryGetValue<IEnumerable<MethodCallRelation>>(cacheKey, out var cached))
            return cached!;
        
        var relations = await _symbolRepo.GetMethodRelationsAsync(methodId, direction, ct);
        
        _cache.Set(cacheKey, relations, TimeSpan.FromMinutes(10));
        
        return relations;
    }
}
```

### Background Processing and Optimization

```csharp
// Application/Services/OptimizationService.cs
namespace Roslyn.Mcp.Application.Services;

/// <summary>
/// Background service that optimizes the index for common queries
/// </summary>
public class IndexOptimizationService : BackgroundService
{
    private readonly IServiceProvider _serviceProvider;
    private readonly ILogger<IndexOptimizationService> _logger;
    
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        // Run optimization tasks periodically
        using var timer = new PeriodicTimer(TimeSpan.FromHours(1));
        
        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            try
            {
                await OptimizeIndexAsync(stoppingToken);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Index optimization failed");
            }
        }
    }
    
    private async Task OptimizeIndexAsync(CancellationToken ct)
    {
        using var scope = _serviceProvider.CreateScope();
        await using var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        
        // 1. Rebuild database indexes
        await context.Database.ExecuteSqlRawAsync(
            "VACUUM; ANALYZE;", ct); // SQLite optimization
        
        // 2. Pre-compute common queries
        var commonSymbols = await context.Symbols
            .OrderByDescending(s => s.References.Count)
            .Take(100)
            .ToListAsync(ct);
        
        // 3. Warm up caches with frequently accessed data
        var cache = scope.ServiceProvider.GetRequiredService<IDistributedCache>();
        foreach (var symbol in commonSymbols)
        {
            var cacheKey = $"symbol:{symbol.Id}";
            await cache.SetAsync(cacheKey, symbol, new DistributedCacheEntryOptions
            {
                SlidingExpiration = TimeSpan.FromHours(24)
            }, ct);
        }
        
        _logger.LogInformation("Index optimization completed");
    }
}
```

---

## DDD Architecture Decision: Data-Centric Approach

### Business Domain Analysis

The RoslynAnalyzer MCP server represents a **data-centric analysis service** rather than a traditional behavior-rich domain model. Our primary operations are:

1. **Batch Indexing**: Write-heavy symbol processing during codebase analysis
2. **Complex Querying**: Read-heavy relationship analysis with sophisticated joins
3. **Performance-Critical Operations**: Sub-second response times for large codebases
4. **Graph Traversal**: Call graphs, type hierarchies, and dependency analysis

This workload profile suggests a **data-centric approach** optimized for performance rather than complex aggregate boundaries.

### Repository Pattern Decision

Following analysis of the template architecture and DDD principles for our specific domain:

**Decision: NO repository layer - use `IApplicationDbContext` directly in handlers**

**Rationale:**
- **Template Consistency**: Existing Todo/User handlers inject `IApplicationDbContext` directly
- **Performance Optimization**: No abstraction overhead for data-intensive operations
- **Unit of Work**: DbContext already implements the Unit of Work pattern
- **EF Core Access**: Direct access to Include(), complex joins, and query optimization
- **Testing**: In-memory EF Core provider works seamlessly for testing

**Example Handler Pattern:**
```csharp
internal sealed class FindReferencesQueryHandler(IApplicationDbContext context)
    : IQueryHandler<FindReferencesQuery, FindReferencesResponse>
{
    public async Task<Result<FindReferencesResponse>> Handle(
        FindReferencesQuery query, CancellationToken cancellationToken)
    {
        var references = await context.SymbolReferences
            .Include(r => r.Symbol)
            .Where(r => r.Symbol.SymbolName == query.SymbolName)
            .OrderBy(r => r.FilePath)
            .ThenBy(r => r.Line)
            .ToListAsync(cancellationToken);
            
        // Map to response DTOs...
    }
}
```

### Entity Design Strategy

**Simple Entity Model** without complex aggregate boundaries:

```csharp
// Each concept modeled as separate entity - no complex aggregates
Domain/Model/Symbols/
├── SymbolIndex.cs          // Central symbol entity
├── SymbolReference.cs      // Symbol usage locations  
├── MethodCallRelation.cs   // Caller-callee relationships
├── TypeHierarchy.cs        // Inheritance/interface relationships
├── DependencyRelation.cs   // Namespace/class dependencies
└── IndexingState.cs        // Progress tracking
```

**Benefits:**
- **Optimized for Performance**: Efficient batch writes and complex reads
- **Simple Navigation**: EF Core handles relationships via navigation properties
- **Flexible Querying**: Each entity can be queried independently or joined
- **Scalable**: No aggregate size limitations

### Database Strategy: PostgreSQL Optimization

**Why PostgreSQL over SQLite for Data-Centric Product:**

Our query patterns require sophisticated database capabilities:

**Typical Query Characteristics:**
- Complex multi-table joins for relationship analysis
- Graph traversal queries (call graphs with 3-5 levels depth)
- Large result sets (thousands of references per popular symbol)
- Concurrent read queries during analysis sessions
- Full-text search across code symbols

**PostgreSQL Advantages for Our Use Case:**

1. **Advanced Indexing Capabilities**:
   - GIN/GiST indexes for complex queries
   - Partial indexes for conditional lookups
   - Composite indexes for multi-column optimization

2. **Query Optimization**:
   - Superior query planner for complex joins
   - Better statistics and cost estimation
   - Parallel query execution

3. **Concurrency & Performance**:
   - Better read performance under concurrent load
   - Advanced locking mechanisms
   - Connection pooling optimization

4. **Advanced Features**:
   - JSON support for storing complex symbol metadata
   - Full-text search capabilities for future features
   - Window functions for analytics queries
   - Common Table Expressions (CTEs) for recursive queries

**Critical Index Strategy:**

```sql
-- Primary symbol lookups (most frequent queries)
CREATE INDEX IX_Symbols_Name_Kind ON Symbols (SymbolName, Kind);
CREATE INDEX IX_Symbols_FullyQualified ON Symbols (FullyQualifiedName);

-- File-based navigation and location queries
CREATE INDEX IX_References_File_Line ON SymbolReferences (FilePath, Line);
CREATE INDEX IX_Symbols_Declaration_File ON Symbols (DeclarationFile);

-- Call graph traversal (performance critical for deep analysis)
CREATE INDEX IX_MethodCalls_Caller ON MethodCallRelations (CallerSymbolId);
CREATE INDEX IX_MethodCalls_Callee ON MethodCallRelations (CalleeSymbolId);
CREATE INDEX IX_MethodCalls_Bidirectional ON MethodCallRelations (CallerSymbolId, CalleeSymbolId);

-- Type hierarchy navigation
CREATE INDEX IX_TypeHierarchy_Base ON TypeHierarchies (BaseSymbolId);
CREATE INDEX IX_TypeHierarchy_Derived ON TypeHierarchies (DerivedSymbolId);

-- Dependency analysis
CREATE INDEX IX_Dependencies_From_To ON DependencyRelations (FromSymbolId, ToSymbolId);

-- Project-scoped queries
CREATE INDEX IX_Symbols_Project_Kind ON Symbols (ProjectId, Kind) 
    WHERE DeclarationFile IS NOT NULL;

-- Usage pattern analysis
CREATE INDEX IX_References_Kind ON SymbolReferences (UsageKind);
```

**Performance Expectations:**
- Symbol name lookup: < 10ms (with proper indexes)
- Call graph traversal (depth 3): < 50ms  
- Large reference queries (1000+ results): < 100ms
- Type hierarchy navigation: < 25ms
- Batch symbol insertion: 1000 symbols < 1 second

**SQLite Limitations for Our Use Case:**
- Poor performance on complex multi-table joins
- Limited indexing capabilities
- No advanced query optimization
- Single-writer limitation affects batch operations
- No JSON functions or advanced features

---

## Technology Stack

### Core Dependencies

```xml
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <TargetFramework>net9.0</TargetFramework>
    <Nullable>enable</Nullable>
  </PropertyGroup>

  <ItemGroup>
    <!-- MCP Protocol Implementation -->
    <PackageReference Include="MCPSharp" Version="1.0.0" />
    
    <!-- Roslyn Compiler Platform -->
    <PackageReference Include="Microsoft.CodeAnalysis.CSharp" Version="4.8.0" />
    <PackageReference Include="Microsoft.CodeAnalysis.Workspaces.MSBuild" Version="4.8.0" />
    <PackageReference Include="Microsoft.CodeAnalysis.CSharp.Features" Version="4.8.0" />
    <PackageReference Include="Microsoft.Build.Locator" Version="1.6.10" />
    
    <!-- Entity Framework Core with SQLite -->
    <PackageReference Include="Microsoft.EntityFrameworkCore.Sqlite" Version="9.0.0" />
    <PackageReference Include="Microsoft.EntityFrameworkCore.Design" Version="9.0.0" />
    <PackageReference Include="EFCore.BulkExtensions" Version="8.0.0" />
    
    <!-- Caching -->
    <PackageReference Include="Microsoft.Extensions.Caching.StackExchangeRedis" Version="9.0.0" />
    <PackageReference Include="Microsoft.Extensions.Caching.Memory" Version="9.0.0" />
    
    <!-- Application Architecture -->
    <!-- Note: Using custom CQRS implementation instead of MediatR -->
    <PackageReference Include="FluentValidation.AspNetCore" Version="11.3.0" />
    <PackageReference Include="AutoMapper.Extensions.Microsoft.DependencyInjection" Version="12.0.1" />
    <PackageReference Include="Scrutor" Version="4.2.2" /> <!-- For assembly scanning -->
    
    <!-- Resilience and Performance -->
    <PackageReference Include="Polly" Version="8.2.0" />
    <PackageReference Include="System.Linq.Async" Version="6.0.1" />
    <PackageReference Include="System.Threading.Channels" Version="9.0.0" />
    
    <!-- Utilities -->
    <PackageReference Include="Ardalis.GuardClauses" Version="4.2.0" />
    <PackageReference Include="Humanizer.Core" Version="2.14.1" />
    
    <!-- Logging and Monitoring -->
    <PackageReference Include="Serilog.AspNetCore" Version="8.0.0" />
    <PackageReference Include="Serilog.Sinks.Seq" Version="6.0.0" />
    
    <!-- Testing (in test projects) -->
    <PackageReference Include="Microsoft.NET.Test.Sdk" Version="17.8.0" />
    <PackageReference Include="xunit" Version="2.6.2" />
    <PackageReference Include="FluentAssertions" Version="6.12.0" />
    <PackageReference Include="NSubstitute" Version="5.1.0" />
  </ItemGroup>
</Project>
```

### Dependency Injection Configuration

```csharp
// McpServer/Program.cs
var builder = WebApplication.CreateBuilder(args);

// Configure services
builder.Services.AddDbContextFactory<AppDbContext>(options =>
{
    options.UseNpgsql(builder.Configuration.GetConnectionString("DefaultConnection"));
    options.EnableSensitiveDataLogging(builder.Environment.IsDevelopment());
});

// Add Redis distributed cache
builder.Services.AddStackExchangeRedisCache(options =>
{
    options.Configuration = builder.Configuration.GetConnectionString("Redis");
    options.InstanceName = "RoslynMcp";
});

// Add in-memory cache
builder.Services.AddMemoryCache(options =>
{
    options.SizeLimit = 1000; // Maximum number of entries
});

// Register SharedKernel services
builder.Services.AddSingleton<IDateTimeProvider, SystemDateTimeProvider>();

// Register core services
builder.Services.AddSingleton<IWorkspaceService, WorkspaceService>();
builder.Services.AddScoped<ISemanticAnalysisService, SemanticAnalysisService>();
builder.Services.AddScoped<ISyntaxAnalysisService, SyntaxAnalysisService>();

// Register repositories
builder.Services.AddScoped<ISymbolRepository, SymbolRepository>();

// Register application services
builder.Services.AddScoped<IIndexingService, RoslynIndexingService>();
builder.Services.AddScoped<IQueryService, QueryService>();

// Decorate with caching
builder.Services.Decorate<IQueryService, CachedQueryService>();

// Register CQRS infrastructure
builder.Services.AddScoped<ICommandDispatcher, CommandDispatcher>();
builder.Services.AddScoped<IQueryDispatcher, QueryDispatcher>();
builder.Services.AddScoped<IDomainEventDispatcher, DomainEventDispatcher>();

// Register all command and query handlers
builder.Services.Scan(scan => scan
    .FromAssembliesOf(typeof(FindReferencesQueryHandler))
    .AddClasses(classes => classes.AssignableTo(typeof(ICommandHandler<>)))
    .AsImplementedInterfaces()
    .WithScopedLifetime()
    .AddClasses(classes => classes.AssignableTo(typeof(ICommandHandler<,>)))
    .AsImplementedInterfaces()
    .WithScopedLifetime()
    .AddClasses(classes => classes.AssignableTo(typeof(IQueryHandler<,>)))
    .AsImplementedInterfaces()
    .WithScopedLifetime()
    .AddClasses(classes => classes.AssignableTo(typeof(IDomainEventHandler<>)))
    .AsImplementedInterfaces()
    .WithScopedLifetime());

// Add background services
builder.Services.AddHostedService<IncrementalIndexingService>();
builder.Services.AddHostedService<IndexOptimizationService>();

// Configure MCP server
builder.Services.AddMcpServer(options =>
{
    options.ServerName = "roslyn-mcp";
    options.ServerVersion = "1.0.0";
});

// Register MCP handlers
builder.Services.Scan(scan => scan
    .FromAssembliesOf(typeof(FindReferencesHandler))
    .AddClasses(classes => classes.AssignableTo(typeof(IMcpHandler<,>)))
    .AsImplementedInterfaces()
    .WithScopedLifetime());

var app = builder.Build();

// Initialize database
using (var scope = app.Services.CreateScope())
{
    var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    await context.Database.EnsureCreatedAsync();
}

// Configure MCP endpoint routing
app.UseMcpEndpoints();

// Global error handling
app.UseExceptionHandler(exceptionHandlerApp =>
{
    exceptionHandlerApp.Run(async context =>
    {
        var logger = context.RequestServices.GetRequiredService<ILogger<Program>>();
        var exceptionHandlerFeature = context.Features.Get<IExceptionHandlerFeature>();
        
        if (exceptionHandlerFeature?.Error != null)
        {
            logger.LogError(exceptionHandlerFeature.Error, "Unhandled exception occurred");
            
            await context.Response.WriteAsJsonAsync(new
            {
                error = new
                {
                    code = "INTERNAL_ERROR",
                    message = "An internal error occurred",
                    details = app.Environment.IsDevelopment() ? exceptionHandlerFeature.Error.Message : null
                }
            });
        }
    });
});

app.Run();

// Infrastructure/Services/SystemDateTimeProvider.cs
namespace Roslyn.Mcp.Infrastructure.Services;

public sealed class SystemDateTimeProvider : IDateTimeProvider
{
    public DateTime UtcNow => DateTime.UtcNow;
}

// Infrastructure/Dispatchers/DomainEventDispatcher.cs
namespace Roslyn.Mcp.Infrastructure.Dispatchers;

public sealed class DomainEventDispatcher : IDomainEventDispatcher
{
    private readonly IServiceProvider _serviceProvider;
    private readonly ILogger<DomainEventDispatcher> _logger;
    
    public DomainEventDispatcher(IServiceProvider serviceProvider, ILogger<DomainEventDispatcher> logger)
    {
        _serviceProvider = serviceProvider;
        _logger = logger;
    }
    
    public async Task Dispatch(IDomainEvent domainEvent, CancellationToken cancellationToken = default)
    {
        var eventType = domainEvent.GetType();
        var handlerType = typeof(IDomainEventHandler<>).MakeGenericType(eventType);
        
        var handlers = _serviceProvider.GetServices(handlerType);
        
        foreach (var handler in handlers)
        {
            try
            {
                var handleMethod = handlerType.GetMethod(nameof(IDomainEventHandler<IDomainEvent>.Handle));
                if (handleMethod != null)
                {
                    await (Task)handleMethod.Invoke(handler, new object[] { domainEvent, cancellationToken })!;
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error handling domain event {EventType}", eventType.Name);
                // Decide on error handling strategy - fail fast or continue
            }
        }
    }
}
```

---

## DDD Architecture Decision: Data-Centric Approach

### Business Domain Analysis

The RoslynAnalyzer MCP server represents a **data-centric analysis service** rather than a traditional behavior-rich domain model. Our primary operations are:

1. **Batch Indexing**: Write-heavy symbol processing during codebase analysis
2. **Complex Querying**: Read-heavy relationship analysis with sophisticated joins
3. **Performance-Critical Operations**: Sub-second response times for large codebases
4. **Graph Traversal**: Call graphs, type hierarchies, and dependency analysis

This workload profile suggests a **data-centric approach** optimized for performance rather than complex aggregate boundaries.

### Repository Pattern Decision

Following analysis of the template architecture and DDD principles for our specific domain:

**Decision: NO repository layer - use `IApplicationDbContext` directly in handlers**

**Rationale:**
- **Template Consistency**: Existing Todo/User handlers inject `IApplicationDbContext` directly
- **Performance Optimization**: No abstraction overhead for data-intensive operations
- **Unit of Work**: DbContext already implements the Unit of Work pattern
- **EF Core Access**: Direct access to Include(), complex joins, and query optimization
- **Testing**: In-memory EF Core provider works seamlessly for testing

**Example Handler Pattern:**
```csharp
internal sealed class FindReferencesQueryHandler(IApplicationDbContext context)
    : IQueryHandler<FindReferencesQuery, FindReferencesResponse>
{
    public async Task<Result<FindReferencesResponse>> Handle(
        FindReferencesQuery query, CancellationToken cancellationToken)
    {
        var references = await context.SymbolReferences
            .Include(r => r.Symbol)
            .Where(r => r.Symbol.SymbolName == query.SymbolName)
            .OrderBy(r => r.FilePath)
            .ThenBy(r => r.Line)
            .ToListAsync(cancellationToken);
            
        // Map to response DTOs...
    }
}
```

### Entity Design Strategy

**Simple Entity Model** without complex aggregate boundaries:

```csharp
// Each concept modeled as separate entity - no complex aggregates
Domain/Model/Symbols/
├── SymbolIndex.cs          // Central symbol entity
├── SymbolReference.cs      // Symbol usage locations  
├── MethodCallRelation.cs   // Caller-callee relationships
├── TypeHierarchy.cs        // Inheritance/interface relationships
├── DependencyRelation.cs   // Namespace/class dependencies
└── IndexingState.cs        // Progress tracking
```

**Benefits:**
- **Optimized for Performance**: Efficient batch writes and complex reads
- **Simple Navigation**: EF Core handles relationships via navigation properties
- **Flexible Querying**: Each entity can be queried independently or joined
- **Scalable**: No aggregate size limitations

### Database Strategy: PostgreSQL Optimization

**Why PostgreSQL over SQLite for Data-Centric Product:**

Our query patterns require sophisticated database capabilities:

**Typical Query Characteristics:**
- Complex multi-table joins for relationship analysis
- Graph traversal queries (call graphs with 3-5 levels depth)
- Large result sets (thousands of references per popular symbol)
- Concurrent read queries during analysis sessions
- Full-text search across code symbols

**PostgreSQL Advantages for Our Use Case:**

1. **Advanced Indexing Capabilities**:
   - GIN/GiST indexes for complex queries
   - Partial indexes for conditional lookups
   - Composite indexes for multi-column optimization

2. **Query Optimization**:
   - Superior query planner for complex joins
   - Better statistics and cost estimation
   - Parallel query execution

3. **Concurrency & Performance**:
   - Better read performance under concurrent load
   - Advanced locking mechanisms
   - Connection pooling optimization

4. **Advanced Features**:
   - JSON support for storing complex symbol metadata
   - Full-text search capabilities for future features
   - Window functions for analytics queries
   - Common Table Expressions (CTEs) for recursive queries

**Critical Index Strategy:**

```sql
-- Primary symbol lookups (most frequent queries)
CREATE INDEX IX_Symbols_Name_Kind ON Symbols (SymbolName, Kind);
CREATE INDEX IX_Symbols_FullyQualified ON Symbols (FullyQualifiedName);

-- File-based navigation and location queries
CREATE INDEX IX_References_File_Line ON SymbolReferences (FilePath, Line);
CREATE INDEX IX_Symbols_Declaration_File ON Symbols (DeclarationFile);

-- Call graph traversal (performance critical for deep analysis)
CREATE INDEX IX_MethodCalls_Caller ON MethodCallRelations (CallerSymbolId);
CREATE INDEX IX_MethodCalls_Callee ON MethodCallRelations (CalleeSymbolId);
CREATE INDEX IX_MethodCalls_Bidirectional ON MethodCallRelations (CallerSymbolId, CalleeSymbolId);

-- Type hierarchy navigation
CREATE INDEX IX_TypeHierarchy_Base ON TypeHierarchies (BaseSymbolId);
CREATE INDEX IX_TypeHierarchy_Derived ON TypeHierarchies (DerivedSymbolId);

-- Dependency analysis
CREATE INDEX IX_Dependencies_From_To ON DependencyRelations (FromSymbolId, ToSymbolId);

-- Project-scoped queries
CREATE INDEX IX_Symbols_Project_Kind ON Symbols (ProjectId, Kind) 
    WHERE DeclarationFile IS NOT NULL;

-- Usage pattern analysis
CREATE INDEX IX_References_Kind ON SymbolReferences (UsageKind);
```

**Performance Expectations:**
- Symbol name lookup: < 10ms (with proper indexes)
- Call graph traversal (depth 3): < 50ms  
- Large reference queries (1000+ results): < 100ms
- Type hierarchy navigation: < 25ms
- Batch symbol insertion: 1000 symbols < 1 second

**SQLite Limitations for Our Use Case:**
- Poor performance on complex multi-table joins
- Limited indexing capabilities
- No advanced query optimization
- Single-writer limitation affects batch operations
- No JSON functions or advanced features

---

## Summary

This technical design extends the original Roslyn MCP specification with a concrete implementation strategy that addresses the key performance and architectural challenges:

1. **Two-Mode Architecture**: Separates expensive Roslyn analysis (Mode 1) from fast database queries (Mode 2), ensuring sub-second response times for MCP operations while maintaining accuracy through incremental updates.

2. **Data-Centric DDD Approach**: Recognizes that our domain is fundamentally about data analysis and querying, leading to the decision to use `IApplicationDbContext` directly in handlers rather than adding repository abstractions that would hinder performance.

3. **PostgreSQL for Complex Queries**: Selected PostgreSQL over SQLite due to superior query optimization, advanced indexing capabilities, and better performance for our complex multi-table joins and graph traversal queries.

4. **Full Implementation Over Walking Skeleton**: Given our robust test infrastructure and TestAssets.CustomersApi as predictable test data, we skip the traditional walking skeleton approach in favor of building the complete Roslyn implementation immediately. This provides:
   - Real feedback about integration complexity
   - Immediate validation against known code structures
   - No throwaway mock code
   - Better architectural decisions based on actual requirements

5. **Clean Architecture with Pragmatic Choices**: Clear separation of concerns with Domain, Infrastructure, Application, and McpServer layers, while making pragmatic decisions like direct DbContext usage where it improves performance and maintainability.

6. **Custom CQRS Implementation**: Following best practices without external dependencies, using the Result pattern for consistent error handling and domain events for decoupled communication.

7. **Performance-First Design**: Multi-level caching (Memory + Redis), optimized database indexes, batch processing, and incremental updates ensure the system scales to large codebases while maintaining responsiveness.

8. **TestAssets.CustomersApi Validation**: Using a real ASP.NET 9 API project as our test subject provides predictable, verifiable results for integration testing, ensuring our Roslyn analysis produces accurate results.

The design prioritizes performance and accuracy equally, using pre-computed indexes for speed while maintaining freshness through incremental updates. This approach delivers immediate value while building a foundation that can evolve with changing requirements.