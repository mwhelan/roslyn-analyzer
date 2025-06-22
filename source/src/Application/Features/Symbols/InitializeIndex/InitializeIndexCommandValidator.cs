using FluentValidation;
using RoslynAnalyzer.Application.Abstractions.IO;

namespace RoslynAnalyzer.Application.Features.Symbols.InitializeIndex;

internal sealed class InitializeIndexCommandValidator : AbstractValidator<InitializeIndexCommand>
{
    public InitializeIndexCommandValidator(IFileSystem fileSystem)
    {
        RuleFor(c => c.SolutionPath)
            .NotEmpty()
            .WithMessage("Solution path is required");

        RuleFor(c => c.SolutionPath)
            .Must(fileSystem.Exists)
            .WithMessage(c => $"Solution file not found: {c.SolutionPath}")
            .When(c => !string.IsNullOrWhiteSpace(c.SolutionPath));
    }
}