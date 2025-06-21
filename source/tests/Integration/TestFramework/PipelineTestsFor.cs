using RoslynAnalyzer.Application.Abstractions.Messaging;
using RoslynAnalyzer.SharedKernel;

namespace Tests.Integration.RoslynAnalyzer.TestFramework;

/// <summary>
/// Base class for testing CQRS pipelines using a specific request, result, and handler.
/// It leverages the existing DI container with automatic decoration (validation, logging)
/// and provides a clean API for testing complete request pipelines.
/// Inherits from IntegrationTestsFor to provide database and DI infrastructure.
/// </summary>
/// <typeparam name="TRequest">The type of the request being tested.</typeparam>
/// <typeparam name="TResponse">The type of the response expected from the handler.</typeparam>
/// <typeparam name="THandler">The handler being tested that processes the request.</typeparam>
public abstract class PipelineTestsFor<TRequest, TResponse, THandler> : IntegrationTestsFor<PipelineRunner<TRequest, TResponse>>
    where TRequest : class, ICommand<TResponse>
    where TResponse : class
    where THandler : class, ICommandHandler<TRequest, TResponse>
{
    protected PipelineTestsFor(AssemblyFixture assemblyFixture) : base(assemblyFixture)
    {
    }

    protected override PipelineRunner<TRequest, TResponse> CreateSystemUnderTest()
    {
        // Resolve the handler from DI - this gets the fully decorated handler
        // with validation, logging, and any other decorators automatically applied
        var handler = Resolve<ICommandHandler<TRequest, TResponse>>();
        
        return new PipelineRunner<TRequest, TResponse>(handler);
    }
}

/// <summary>
/// Specialized version for queries that don't return responses
/// </summary>
/// <typeparam name="TQuery">The type of the query being tested.</typeparam>
/// <typeparam name="TResponse">The type of the response expected from the handler.</typeparam>
/// <typeparam name="THandler">The handler being tested that processes the query.</typeparam>
public abstract class QueryPipelineTestsFor<TQuery, TResponse, THandler> : IntegrationTestsFor<QueryPipelineRunner<TQuery, TResponse>>
    where TQuery : class, IQuery<TResponse>
    where TResponse : class
    where THandler : class, IQueryHandler<TQuery, TResponse>
{
    protected QueryPipelineTestsFor(AssemblyFixture assemblyFixture) : base(assemblyFixture)
    {
    }

    protected override QueryPipelineRunner<TQuery, TResponse> CreateSystemUnderTest()
    {
        var handler = Resolve<IQueryHandler<TQuery, TResponse>>();
        return new QueryPipelineRunner<TQuery, TResponse>(handler);
    }
}

/// <summary>
/// Runs a CQRS command pipeline by calling the decorated handler from DI.
/// Much simpler than the MediatR version since our decorators are automatically applied.
/// </summary>
/// <typeparam name="TRequest">The type of the request being handled.</typeparam>
/// <typeparam name="TResponse">The type of the response expected from the handler.</typeparam>
public class PipelineRunner<TRequest, TResponse> 
    where TRequest : ICommand<TResponse>
{
    private readonly ICommandHandler<TRequest, TResponse> _handler;

    public PipelineRunner(ICommandHandler<TRequest, TResponse> handler)
    {
        _handler = handler;
    }

    /// <summary>
    /// Sends the request through the decorated handler pipeline.
    /// The handler is already decorated with validation, logging, etc. from DI.
    /// </summary>
    /// <param name="request">The request to handle.</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>The response from the handler after passing through all decorators.</returns>
    public Task<Result<TResponse>> Handle(TRequest request, CancellationToken cancellationToken = default)
    {
        return _handler.Handle(request, cancellationToken);
    }
}

/// <summary>
/// Runs a CQRS query pipeline by calling the decorated handler from DI.
/// </summary>
/// <typeparam name="TQuery">The type of the query being handled.</typeparam>
/// <typeparam name="TResponse">The type of the response expected from the handler.</typeparam>
public class QueryPipelineRunner<TQuery, TResponse> 
    where TQuery : IQuery<TResponse>
{
    private readonly IQueryHandler<TQuery, TResponse> _handler;

    public QueryPipelineRunner(IQueryHandler<TQuery, TResponse> handler)
    {
        _handler = handler;
    }

    /// <summary>
    /// Sends the query through the decorated handler pipeline.
    /// </summary>
    /// <param name="query">The query to handle.</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>The response from the handler after passing through all decorators.</returns>
    public Task<Result<TResponse>> Handle(TQuery query, CancellationToken cancellationToken = default)
    {
        return _handler.Handle(query, cancellationToken);
    }
}