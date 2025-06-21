using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.Extensions.Logging;
using RoslynAnalyzer.Domain.Model.Symbols;

namespace RoslynAnalyzer.Infrastructure.Roslyn;

/// <summary>
/// Walks syntax trees and extracts symbol information for indexing
/// </summary>
public sealed class SymbolIndexingWalker : CSharpSyntaxWalker
{
    private readonly SemanticModel _semanticModel;
    private readonly string _projectId;
    private readonly string _filePath;
    private readonly ILogger<SymbolIndexingWalker> _logger;
    private readonly bool _symbolsOnly;

    public List<SymbolIndex> DiscoveredSymbols { get; } = new();
    public List<SymbolReference> DiscoveredReferences { get; } = new();
    public List<MethodCallRelation> DiscoveredMethodCalls { get; } = new();
    public List<TypeHierarchy> DiscoveredTypeHierarchies { get; } = new();
    public List<DependencyRelation> DiscoveredDependencies { get; } = new();
    
    // Lookup to map symbols to their SymbolIndex entities for proper relationships
    private readonly Dictionary<string, SymbolIndex> _symbolLookup;

    public SymbolIndexingWalker(
        SemanticModel semanticModel,
        string projectId,
        string filePath,
        ILogger<SymbolIndexingWalker> logger,
        Dictionary<string, SymbolIndex>? sharedSymbolLookup = null,
        bool symbolsOnly = false)
        : base(SyntaxWalkerDepth.Node)
    {
        _semanticModel = semanticModel;
        _projectId = projectId;
        _filePath = filePath;
        _logger = logger;
        _symbolLookup = sharedSymbolLookup ?? new Dictionary<string, SymbolIndex>();
        _symbolsOnly = symbolsOnly;
    }

    public override void VisitClassDeclaration(ClassDeclarationSyntax node)
    {
        try
        {
            var symbol = _semanticModel.GetDeclaredSymbol(node);
            if (symbol != null)
            {
                var symbolKey = GetSymbolKey(symbol);
                if (!_symbolLookup.ContainsKey(symbolKey))
                {
                    var symbolIndex = CreateSymbolIndex(symbol, node, Domain.Model.Symbols.SymbolKind.Class);
                    DiscoveredSymbols.Add(symbolIndex);
                    _symbolLookup[symbolKey] = symbolIndex;
                }

                // Track inheritance relationships (only in second pass)
                if (!_symbolsOnly && node.BaseList != null)
                {
                    foreach (var baseType in node.BaseList.Types)
                    {
                        if (_semanticModel.GetSymbolInfo(baseType.Type).Symbol is INamedTypeSymbol baseSymbol)
                        {
                            var typeHierarchy = CreateTypeHierarchy(symbol, baseSymbol);
                            if (typeHierarchy != null)
                            {
                                DiscoveredTypeHierarchies.Add(typeHierarchy);
                            }
                        }
                    }
                }
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Error processing class declaration {ClassName} in {FilePath}",
                node.Identifier.ValueText, _filePath);
        }

        base.VisitClassDeclaration(node);
    }

    public override void VisitInterfaceDeclaration(InterfaceDeclarationSyntax node)
    {
        try
        {
            var symbol = _semanticModel.GetDeclaredSymbol(node);
            if (symbol != null)
            {
                var symbolKey = GetSymbolKey(symbol);
                if (!_symbolLookup.ContainsKey(symbolKey))
                {
                    var symbolIndex = CreateSymbolIndex(symbol, node, Domain.Model.Symbols.SymbolKind.Interface);
                    DiscoveredSymbols.Add(symbolIndex);
                    _symbolLookup[symbolKey] = symbolIndex;
                }
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Error processing interface declaration {InterfaceName} in {FilePath}",
                node.Identifier.ValueText, _filePath);
        }

        base.VisitInterfaceDeclaration(node);
    }

    public override void VisitMethodDeclaration(MethodDeclarationSyntax node)
    {
        try
        {
            var symbol = _semanticModel.GetDeclaredSymbol(node);
            if (symbol != null)
            {
                var symbolKey = GetSymbolKey(symbol);
                if (!_symbolLookup.ContainsKey(symbolKey))
                {
                    var symbolIndex = CreateSymbolIndex(symbol, node, Domain.Model.Symbols.SymbolKind.Method);
                    DiscoveredSymbols.Add(symbolIndex);
                    _symbolLookup[symbolKey] = symbolIndex;
                }
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Error processing method declaration {MethodName} in {FilePath}",
                node.Identifier.ValueText, _filePath);
        }

        base.VisitMethodDeclaration(node);
    }

    public override void VisitPropertyDeclaration(PropertyDeclarationSyntax node)
    {
        try
        {
            var symbol = _semanticModel.GetDeclaredSymbol(node);
            if (symbol != null)
            {
                var symbolKey = GetSymbolKey(symbol);
                if (!_symbolLookup.ContainsKey(symbolKey))
                {
                    var symbolIndex = CreateSymbolIndex(symbol, node, Domain.Model.Symbols.SymbolKind.Property);
                    DiscoveredSymbols.Add(symbolIndex);
                    _symbolLookup[symbolKey] = symbolIndex;
                }
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Error processing property declaration {PropertyName} in {FilePath}",
                node.Identifier.ValueText, _filePath);
        }

        base.VisitPropertyDeclaration(node);
    }

    public override void VisitInvocationExpression(InvocationExpressionSyntax node)
    {
        try
        {
            var symbolInfo = _semanticModel.GetSymbolInfo(node);
            if (symbolInfo.Symbol is IMethodSymbol methodSymbol)
            {
                // Create symbol reference for the method call (in both passes)
                var reference = CreateSymbolReference(node, ReferenceKind.Call);
                if (reference != null)
                {
                    DiscoveredReferences.Add(reference);
                }

                // Try to find the containing method to create a method call relation (only in second pass)
                if (!_symbolsOnly)
                {
                    var containingMethod = GetContainingMethod(node);
                    if (containingMethod != null)
                    {
                        var methodCall = CreateMethodCallRelation(containingMethod, methodSymbol, node);
                        if (methodCall != null)
                        {
                            DiscoveredMethodCalls.Add(methodCall);
                        }
                    }
                }
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Error processing method invocation in {FilePath} at line {Line}",
                _filePath, node.GetLocation().GetLineSpan().StartLinePosition.Line + 1);
        }

        base.VisitInvocationExpression(node);
    }

    public override void VisitIdentifierName(IdentifierNameSyntax node)
    {
        try
        {
            var symbolInfo = _semanticModel.GetSymbolInfo(node);
            if (symbolInfo.Symbol != null && !IsDeclaration(node))
            {
                var referenceKind = DetermineReferenceKind(node);
                var reference = CreateSymbolReference(node, referenceKind);
                if (reference != null)
                {
                    DiscoveredReferences.Add(reference);
                }
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Error processing identifier {Identifier} in {FilePath}",
                node.Identifier.ValueText, _filePath);
        }

        base.VisitIdentifierName(node);
    }

    private SymbolIndex CreateSymbolIndex(ISymbol symbol, SyntaxNode node, Domain.Model.Symbols.SymbolKind kind)
    {
        var location = node.GetLocation();
        var lineSpan = location.GetLineSpan();

        return new SymbolIndex
        {
            Id = Guid.NewGuid(),
            SymbolName = symbol.Name,
            FullyQualifiedName = symbol.ToDisplayString(),
            Kind = kind,
            ProjectId = _projectId,
            DeclarationFile = _filePath,
            DeclarationLine = lineSpan.StartLinePosition.Line + 1, // Convert to 1-based
            DeclarationColumn = lineSpan.StartLinePosition.Character + 1,
            LastIndexed = DateTime.UtcNow,
            FileContentHash = GetFileContentHash()
        };
    }

    private SymbolReference? CreateSymbolReference(SyntaxNode node, ReferenceKind kind)
    {
        var location = node.GetLocation();
        var lineSpan = location.GetLineSpan();

        // Get the symbol being referenced
        var symbolInfo = _semanticModel.GetSymbolInfo(node);
        if (symbolInfo.Symbol == null)
        {
            return null;
        }

        // Try to find the corresponding SymbolIndex
        var symbolKey = GetSymbolKey(symbolInfo.Symbol);
        if (!_symbolLookup.TryGetValue(symbolKey, out var symbolIndex))
        {
            // Symbol not found in our lookup - might be external reference
            // For now, skip external references
            return null;
        }

        // Get code snippet with context
        var codeSnippet = GetCodeSnippet(node);

        var reference = new SymbolReference
        {
            Id = Guid.NewGuid(),
            SymbolIndexId = symbolIndex.Id,
            // Don't set navigation property - let EF Core handle it
            FilePath = _filePath,
            Line = lineSpan.StartLinePosition.Line + 1,
            Column = lineSpan.StartLinePosition.Character + 1,
            UsageKind = kind,
            CodeSnippet = codeSnippet,
            ContextJson = EmptyJson
        };

        return reference;
    }

    private TypeHierarchy? CreateTypeHierarchy(INamedTypeSymbol derivedType, INamedTypeSymbol baseType)
    {
        // Try to find the corresponding SymbolIndex entities
        var derivedKey = GetSymbolKey(derivedType);
        var baseKey = GetSymbolKey(baseType);
        
        if (!_symbolLookup.TryGetValue(derivedKey, out var derivedSymbol))
        {
            // Derived type not found in our symbols - skip this relationship
            return null;
        }
        
        if (!_symbolLookup.TryGetValue(baseKey, out var baseSymbol))
        {
            // Base type might be external (like ControllerBase, System.Object) - skip for now
            // We only track inheritance relationships within the analyzed project
            return null;
        }

        var relationshipKind = baseType.TypeKind == TypeKind.Interface
            ? TypeRelationshipKind.Implementation
            : TypeRelationshipKind.BaseClass;

        return new TypeHierarchy
        {
            Id = Guid.NewGuid(),
            DerivedSymbolId = derivedSymbol.Id,
            BaseSymbolId = baseSymbol.Id,
            // Don't set navigation properties - let EF Core handle them
            RelationshipKind = relationshipKind,
            IsDirect = true,
            Depth = 0
        };
    }

    private MethodCallRelation? CreateMethodCallRelation(IMethodSymbol caller, IMethodSymbol callee, SyntaxNode callSite)
    {
        // Try to find the corresponding SymbolIndex entities
        var callerKey = GetSymbolKey(caller);
        var calleeKey = GetSymbolKey(callee);
        
        if (!_symbolLookup.TryGetValue(callerKey, out var callerSymbol))
        {
            // Caller not found in our symbols - skip this relationship
            return null;
        }
        
        if (!_symbolLookup.TryGetValue(calleeKey, out var calleeSymbol))
        {
            // Callee might be external method - skip for now
            return null;
        }

        var location = callSite.GetLocation();
        var lineSpan = location.GetLineSpan();

        return new MethodCallRelation
        {
            Id = Guid.NewGuid(),
            CallerSymbolId = callerSymbol.Id,
            CalleeSymbolId = calleeSymbol.Id,
            // Don't set navigation properties - let EF Core handle them
            FilePath = _filePath,
            Line = lineSpan.StartLinePosition.Line + 1,
            Column = lineSpan.StartLinePosition.Character + 1,
            IsDirectCall = DetermineCallType(callee) == CallType.Direct,
            CallType = DetermineCallType(callee),
            IsAwaited = IsAwaitedCall(callSite)
        };
    }

    private IMethodSymbol? GetContainingMethod(SyntaxNode node)
    {
        var methodDeclaration = node.Ancestors().OfType<MethodDeclarationSyntax>().FirstOrDefault();
        if (methodDeclaration != null)
        {
            return _semanticModel.GetDeclaredSymbol(methodDeclaration);
        }

        return null;
    }

    private string GetSymbolKey(ISymbol symbol)
    {
        // Create a consistent key for symbol lookup
        var kind = MapSymbolKind(symbol);
        return $"{symbol.ToDisplayString()}_{kind}_{_projectId}";
    }

    private Domain.Model.Symbols.SymbolKind MapSymbolKind(ISymbol symbol)
    {
        return symbol.Kind switch
        {
            Microsoft.CodeAnalysis.SymbolKind.NamedType => symbol is INamedTypeSymbol namedType
                ? namedType.TypeKind switch
                {
                    TypeKind.Class => Domain.Model.Symbols.SymbolKind.Class,
                    TypeKind.Interface => Domain.Model.Symbols.SymbolKind.Interface,
                    TypeKind.Struct => Domain.Model.Symbols.SymbolKind.Struct,
                    TypeKind.Enum => Domain.Model.Symbols.SymbolKind.Enum,
                    TypeKind.Delegate => Domain.Model.Symbols.SymbolKind.Delegate,
                    _ => Domain.Model.Symbols.SymbolKind.Class
                }
                : Domain.Model.Symbols.SymbolKind.Class,
            Microsoft.CodeAnalysis.SymbolKind.Method => Domain.Model.Symbols.SymbolKind.Method,
            Microsoft.CodeAnalysis.SymbolKind.Property => Domain.Model.Symbols.SymbolKind.Property,
            Microsoft.CodeAnalysis.SymbolKind.Field => Domain.Model.Symbols.SymbolKind.Field,
            Microsoft.CodeAnalysis.SymbolKind.Event => Domain.Model.Symbols.SymbolKind.Event,
            Microsoft.CodeAnalysis.SymbolKind.Namespace => Domain.Model.Symbols.SymbolKind.Namespace,
            _ => Domain.Model.Symbols.SymbolKind.Class
        };
    }

    private ReferenceKind DetermineReferenceKind(SyntaxNode node)
    {
        var parent = node.Parent;

        return parent switch
        {
            AssignmentExpressionSyntax assignment when assignment.Left == node => ReferenceKind.Write,
            ArgumentSyntax => ReferenceKind.Parameter,
            ReturnStatementSyntax => ReferenceKind.Return,
            InvocationExpressionSyntax => ReferenceKind.Call,
            _ => ReferenceKind.Read
        };
    }

    private CallType DetermineCallType(IMethodSymbol method)
    {
        if (method.IsStatic)
        {
            return CallType.Static;
        }

        if (method.IsAsync)
        {
            return CallType.Async;
        }

        if (method.IsVirtual || method.IsOverride)
        {
            return CallType.Virtual;
        }

        if (method.IsAbstract)
        {
            return CallType.Abstract;
        }

        return CallType.Direct;
    }

    private bool IsAwaitedCall(SyntaxNode callSite)
    {
        return callSite.Parent is AwaitExpressionSyntax;
    }

    private bool IsDeclaration(SyntaxNode node)
    {
        // Check if this identifier is part of a declaration
        return node.Ancestors().Any(ancestor =>
            ancestor is VariableDeclaratorSyntax ||
            ancestor is ParameterSyntax ||
            ancestor is BaseMethodDeclarationSyntax ||
            ancestor is PropertyDeclarationSyntax);
    }

    private string GetCodeSnippet(SyntaxNode node)
    {
        // Get the line containing this node
        var location = node.GetLocation();
        var lineSpan = location.GetLineSpan();
        var sourceText = _semanticModel.SyntaxTree.GetText();

        try
        {
            var line = sourceText.Lines[lineSpan.StartLinePosition.Line];
            return line.ToString().Trim();
        }
        catch
        {
            return node.ToString();
        }
    }

    private const string EmptyJson = "{}";

    private string GetFileContentHash()
    {
        // Simple hash of file path for now - could be actual content hash
        return _filePath.GetHashCode().ToString(System.Globalization.CultureInfo.InvariantCulture);
    }
}