using RoslynAnalyzer.Application.Abstractions.Messaging;
using RoslynAnalyzer.Application.Features.Users.Register;
using RoslynAnalyzer.McpServer.Extensions;
using RoslynAnalyzer.McpServer.Infrastructure;
using RoslynAnalyzer.SharedKernel;

namespace RoslynAnalyzer.McpServer.Endpoints.Users;

internal sealed class Register : IEndpoint
{
    public sealed record Request(string Email, string FirstName, string LastName, string Password);

    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapPost("users/register", async (
            Request request,
            ICommandHandler<RegisterUserCommand, Guid> handler,
            CancellationToken cancellationToken) =>
        {
            var command = new RegisterUserCommand(
                request.Email,
                request.FirstName,
                request.LastName,
                request.Password);

            Result<Guid> result = await handler.Handle(command, cancellationToken);

            return result.Match(Results.Ok<Guid>, CustomResults.Problem);
        })
        .WithTags(Tags.Users);
    }
}
